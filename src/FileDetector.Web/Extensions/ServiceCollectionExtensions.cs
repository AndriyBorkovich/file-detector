using FileDetector.Web.Features.AnalyzeDirectory;
using FileDetector.Web.Shared.Validation;

namespace FileDetector.Web;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddFileDetectorServices(this IServiceCollection services)
    {
        services.AddRazorPages(options =>
        {
            options.RootDirectory = "/Features";
        });

        var snapshotsRoot = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "DirectoryChangeDetector",
            "snapshots");

        services.AddSingleton(new SnapshotStoreOptions(snapshotsRoot));
        services.AddSingleton(new DirectoryScanOptions(
            MaxFileCount: 100,
            MaxFileBytes: 50L * 1024 * 1024,
            ExcludedDirectories: Array.Empty<string>()));

        services.AddSingleton<PathValidator>();
        services.AddSingleton<SnapshotLockManager>();
        services.AddSingleton<SnapshotStore>();
        services.AddSingleton<DirectoryScanner>();
        services.AddScoped<AnalyzeDirectoryHandler>();

        return services;
    }
}
