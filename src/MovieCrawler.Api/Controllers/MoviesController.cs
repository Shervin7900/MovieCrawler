using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MovieCrawler.Core;
using MovieCrawler.Infrastructure;
namespace MovieCrawler.Api.Controllers;
[ApiController]
[Route("api")]
public sealed class MoviesController(MovieDbContext db) : ControllerBase
{
    [HttpGet("movies")]
    public async Task<IActionResult> Movies([FromQuery]int page=1,[FromQuery]int pageSize=50,[FromQuery]string? query=null,CancellationToken ct=default)
    {
        page=Math.Max(1,page); pageSize=Math.Clamp(pageSize,1,100);
        var q=db.Movies.AsNoTracking();
        if(!string.IsNullOrWhiteSpace(query)) q=q.Where(x=>EF.Functions.ILike(x.Title,$"%{query.Trim()}%"));
        var total=await q.CountAsync(ct);
        var items=await q.OrderBy(x=>x.Title).Skip((page-1)*pageSize).Take(pageSize)
            .Select(x=>new{x.Id,x.Title,x.OriginalTitle,x.ReleaseDate,x.OriginalLanguage,x.PosterPath,x.VoteAverage}).ToListAsync(ct);
        return Ok(new{page,pageSize,total,items});
    }
    [HttpGet("crawl-runs")]
    public async Task<IActionResult> Runs([FromQuery]int page=1,[FromQuery]int pageSize=50,CancellationToken ct=default)
    { page=Math.Max(1,page);pageSize=Math.Clamp(pageSize,1,100);var items=await db.CrawlRuns.AsNoTracking().OrderByDescending(x=>x.StartedAt).Skip((page-1)*pageSize).Take(pageSize).ToListAsync(ct);return Ok(new{page,pageSize,items}); }
    [HttpGet("movies/{id:long}/download-links")]
    public async Task<IActionResult> Links(long id,CancellationToken ct=default)
    { if(!await db.Movies.AnyAsync(x=>x.Id==id,ct))return NotFound();return Ok(await db.DownloadLinks.AsNoTracking().Where(x=>x.MovieId==id).ToListAsync(ct)); }
    // Add authentication/authorization before exposing this administrative write endpoint publicly.
    [HttpPost("movies/{id:long}/download-links")]
    public async Task<IActionResult> AddLink(long id,[FromBody]AddDownloadLinkRequest request,CancellationToken ct=default)
    {
        if(!Uri.TryCreate(request.Url,UriKind.Absolute,out var uri)||(uri.Scheme!="https"&&uri.Scheme!="http"))return BadRequest("A valid HTTP(S) URL is required.");
        if(!request.RightsConfirmed||string.IsNullOrWhiteSpace(request.LicenseEvidenceUrl))return BadRequest("Rights confirmation and licence evidence URL are required.");
        var movie=await db.Movies.FindAsync([id],ct);if(movie is null)return NotFound();
        var link=new MovieDownloadLink{MovieId=id,Url=uri.ToString(),Provider=request.Provider,LicenseType=request.LicenseType,LicenseEvidenceUrl=request.LicenseEvidenceUrl,CountryCode=request.CountryCode,IsVerified=false};
        db.DownloadLinks.Add(link);await db.SaveChangesAsync(ct);return CreatedAtAction(nameof(Links),new{id},link);
    }
}
public sealed record AddDownloadLinkRequest(string Url,string Provider,string LicenseType,string LicenseEvidenceUrl,string? CountryCode,bool RightsConfirmed);
