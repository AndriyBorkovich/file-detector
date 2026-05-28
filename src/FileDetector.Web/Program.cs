using FileDetector.Web;

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure();

var app = builder.Build();

app.ConfigurePipeline();

await app.RunAsync();
