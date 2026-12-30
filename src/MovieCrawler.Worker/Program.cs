using Microsoft.EntityFrameworkCore;
using MovieCrawler.Infrastructure;
using Prometheus;
using Serilog;
var builder=Host.CreateApplicationBuilder(args);
builder.Services.AddSerilog((services,log)=>log.Enrich.FromLogContext().WriteTo.Console().WriteTo.Seq(builder.Configuration["Seq:ServerUrl"]??"http://seq:5341"));
var cs=builder.Configuration.GetConnectionString("MovieDatabase")??throw new InvalidOperationException("MovieDatabase connection string is required.");
builder.Services.AddDbContext<MovieDbContext>(o=>o.UseNpgsql(cs));builder.Services.AddHostedService<CrawlerWorker>();
var host=builder.Build();
using(var scope=host.Services.CreateScope()){await scope.ServiceProvider.GetRequiredService<MovieDbContext>().Database.EnsureCreatedAsync();}
var metrics=new MetricServer(port:9091);metrics.Start();
try{await host.RunAsync();}finally{metrics.Stop();}