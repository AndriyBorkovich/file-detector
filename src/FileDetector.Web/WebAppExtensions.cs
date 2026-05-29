using FileDetector.Web.Features.AnalyzeDirectory;
using FileDetector.Web.Shared.Validation;

namespace FileDetector.Web;

public static class WebAppExtensions
{
    public static void Configure(this IServiceCollection services)
    {
        services.AddRazorPages(options => options.RootDirectory = "/Features");

        var snapshotsRoot = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "DirectoryChangeDetector",
            "snapshots");

        services.AddSingleton(new SnapshotStoreOptions(snapshotsRoot));
        services.AddSingleton(new DirectoryScanOptions(
            MaxFileCount: 100,
            MaxFileBytes: 50L * 1024 * 1024,
            ExcludedDirectories: []));

        services.AddSingleton<PathValidator>();
        services.AddSingleton<SnapshotLockManager>();
        services.AddSingleton<SnapshotStore>();
        services.AddSingleton<DirectoryScanner>();
        services.AddScoped<AnalyzeDirectoryHandler>();
    }

    public static void ConfigurePipeline(this WebApplication app)
    {
        if (!app.Environment.IsDevelopment())
        {
            app.UseExceptionHandler("/Error");
            app.UseHsts();
        }

        app.UseHttpsRedirection();

        app.UseStaticFiles();

        app.UseRouting();

        app.UseAuthorization();

        app.MapRazorPages();
    }
}
