using System.Globalization;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using MovieCrawler.Core;
using MovieCrawler.Infrastructure;

namespace MovieCrawler.Worker;

public sealed class CrawlerWorker(
    IServiceScopeFactory scopes,
    IHttpClientFactory clients,
    IConfiguration config,
    ILogger<CrawlerWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var minutes = Math.Clamp(config.GetValue("Crawler:IntervalMinutes", 360), 1, 1440);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                if (config.GetValue("Tmdb:Enabled", true) &&
                    !string.IsNullOrWhiteSpace(config["Tmdb:ReadAccessToken"]))
                {
                    await ImportTmdb(stoppingToken);
                }
                else
                {
                    logger.LogInformation("TMDB ingestion is disabled or no read access token is configured.");
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Crawler cycle failed");
            }

            await Task.Delay(TimeSpan.FromMinutes(minutes), stoppingToken);
        }
    }

    private async Task ImportTmdb(CancellationToken ct)
    {
        using var scope = scopes.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<MovieDbContext>();
        var http = clients.CreateClient("tmdb");
        var maxPages = Math.Clamp(config.GetValue("Crawler:MaxPagesPerRun", 5), 1, 20);

        var run = new CrawlRun
        {
            Source = "TMDB",
            StartedAt = DateTimeOffset.UtcNow,
            Status = "Running"
        };

        db.CrawlRuns.Add(run);
        await db.SaveChangesAsync(ct);

        var imported = 0;

        foreach (var endpoint in new[]
        {
            "movie/now_playing",
            "movie/upcoming",
            "discover/movie?sort_by=popularity.desc"
        })
        {
            for (var page = 1; page <= maxPages; page++)
            {
                var separator = endpoint.Contains('?') ? "&" : "?";
                using var response = await http.GetAsync($"{endpoint}{separator}page={page}", ct);
                response.EnsureSuccessStatusCode();

                await using var stream = await response.Content.ReadAsStreamAsync(ct);
                using var json = await JsonDocument.ParseAsync(stream, cancellationToken: ct);

                if (!json.RootElement.TryGetProperty("results", out var results) ||
                    results.ValueKind != JsonValueKind.Array ||
                    results.GetArrayLength() == 0)
                {
                    break;
                }

                foreach (var item in results.EnumerateArray())
                {
                    var id = item.GetProperty("id").GetInt32().ToString(CultureInfo.InvariantCulture);
                    var title = item.TryGetProperty("title", out var titleElement)
                        ? titleElement.GetString()
                        : null;

                    if (string.IsNullOrWhiteSpace(title))
                    {
                        continue;
                    }

                    var movie = await db.Movies.SingleOrDefaultAsync(
                        x => x.Source == "TMDB" && x.ExternalId == id, ct);

                    if (movie is null)
                    {
                        movie = new Movie { Source = "TMDB", ExternalId = id };
                        db.Movies.Add(movie);
                    }

                    movie.Title = title;
                    movie.OriginalTitle = item.TryGetProperty("original_title", out var originalTitle)
                        ? originalTitle.GetString()
                        : null;
                    movie.OriginalLanguage = item.TryGetProperty("original_language", out var language)
                        ? language.GetString()
                        : null;
                    movie.Overview = item.TryGetProperty("overview", out var overview)
                        ? overview.GetString()
                        : null;
                    movie.PosterPath = item.TryGetProperty("poster_path", out var poster)
                        ? poster.GetString()
                        : null;

                    if (item.TryGetProperty("release_date", out var releaseDate) &&
                        DateOnly.TryParse(releaseDate.GetString(), out var parsedDate))
                    {
                        movie.ReleaseDate = parsedDate;
                    }

                    if (item.TryGetProperty("vote_average", out var vote) &&
                        vote.TryGetDecimal(out var rating))
                    {
                        movie.VoteAverage = rating;
                    }

                    movie.UpdatedAt = DateTimeOffset.UtcNow;
                    imported++;
                }

                await db.SaveChangesAsync(ct);
            }
        }

        run.ItemsSeen = imported;
        run.Status = "Completed";
        run.FinishedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);

        logger.LogInformation(
            "TMDB ingestion cycle completed. Processed {MovieCount} records.",
            imported);
    }
}
