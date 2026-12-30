using Microsoft.EntityFrameworkCore;
using MovieCrawler.Infrastructure;
using Serilog;
using Prometheus;
var builder = WebApplication.CreateBuilder(args);
builder.Host.UseSerilog((ctx, services, log) => log.Enrich.FromLogContext().WriteTo.Console().WriteTo.Seq(ctx.Configuration["Seq:ServerUrl"] ?? "http://seq:5341"));
var cs = builder.Configuration.GetConnectionString("MovieDatabase") ?? throw new InvalidOperationException("MovieDatabase connection string is required.");
builder.Services.AddDbContext<MovieDbContext>(o => o.UseNpgsql(cs));
builder.Services.AddControllers(); builder.Services.AddEndpointsApiExplorer(); builder.Services.AddSwaggerGen();
builder.Services.AddHealthChecks().AddNpgSql(cs);
var app = builder.Build();
using (var scope = app.Services.CreateScope()) { await scope.ServiceProvider.GetRequiredService<MovieDbContext>().Database.EnsureCreatedAsync(); }
app.UseSerilogRequestLogging(); app.UseDefaultFiles(); app.UseStaticFiles(); app.UseHttpMetrics();
app.UseSwagger(); app.UseSwaggerUI(); app.MapHealthChecks("/health"); app.MapMetrics(); app.MapControllers();
app.Run();