namespace MovieCrawler.Core;

public sealed class Movie
{
    public long Id { get; set; }
    public string ExternalId { get; set; } = "";
    public string Source { get; set; } = "";
    public string Title { get; set; } = "";
    public string? OriginalTitle { get; set; }
    public DateOnly? ReleaseDate { get; set; }
    public string? OriginalLanguage { get; set; }
    public string? Overview { get; set; }
    public string? PosterPath { get; set; }
    public decimal? VoteAverage { get; set; }
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
    public List<MovieDownloadLink> DownloadLinks { get; set; } = [];
}
public sealed class MovieDownloadLink
{
    public long Id { get; set; }
    public long MovieId { get; set; }
    public Movie? Movie { get; set; }
    public string Url { get; set; } = "";
    public string Provider { get; set; } = "";
    public string LicenseType { get; set; } = "";
    public string LicenseEvidenceUrl { get; set; } = "";
    public string? CountryCode { get; set; }
    public bool IsVerified { get; set; }
    public DateTimeOffset? LastCheckedAt { get; set; }
}
public sealed class CrawlRun
{
    public long Id { get; set; }
    public string Source { get; set; } = "";
    public DateTimeOffset StartedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? FinishedAt { get; set; }
    public int ItemsSeen { get; set; }
    public string Status { get; set; } = "Running";
}
