using Microsoft.EntityFrameworkCore;
using MovieCrawler.Core;
namespace MovieCrawler.Infrastructure;
public sealed class MovieDbContext(DbContextOptions<MovieDbContext> options) : DbContext(options)
{
    public DbSet<Movie> Movies => Set<Movie>();
    public DbSet<MovieDownloadLink> DownloadLinks => Set<MovieDownloadLink>();
    public DbSet<CrawlRun> CrawlRuns => Set<CrawlRun>();
    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Movie>().HasIndex(x => new { x.Source, x.ExternalId }).IsUnique();
        b.Entity<Movie>().Property(x => x.Title).HasMaxLength(500);
        b.Entity<MovieDownloadLink>().HasOne(x => x.Movie).WithMany(x => x.DownloadLinks).HasForeignKey(x => x.MovieId);
    }
}