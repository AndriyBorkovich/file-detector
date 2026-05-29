using FileDetector.Web;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddFileDetectorServices();

var app = builder.Build();

app.UseFileDetectorPipeline();

await app.RunAsync();
