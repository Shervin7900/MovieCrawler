using Microsoft.EntityFrameworkCore;
using MovieCrawler.Core;
using MovieCrawler.Infrastructure;
namespace MovieCrawler.Worker;
public sealed class CrawlerWorker(IServiceScopeFactory scopes,IConfiguration config,ILogger<CrawlerWorker> logger):BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var minutes=Math.Clamp(config.GetValue("Crawler:IntervalMinutes",360),1,1440);
        while(!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope=scopes.CreateScope();var db=scope.ServiceProvider.GetRequiredService<MovieDbContext>();
                db.CrawlRuns.Add(new CrawlRun{Source="scheduler",StartedAt=DateTimeOffset.UtcNow,FinishedAt=DateTimeOffset.UtcNow,Status="Idle",ItemsSeen=0});
                await db.SaveChangesAsync(stoppingToken);
                logger.LogInformation("Crawler worker heartbeat completed; provider adapters can run on this schedule.");
            }
            catch(Exception ex){logger.LogError(ex,"Crawler worker cycle failed");}
            await Task.Delay(TimeSpan.FromMinutes(minutes),stoppingToken);
        }
    }
}