using FileDetector.Web.Features.AnalyzeDirectory;
using FileDetector.Web.Shared.FileSystem;
using FileDetector.Web.Shared.Validation;
using Microsoft.Extensions.Logging.Abstractions;

namespace FileDetector.Tests;

public sealed class TempDirectory : IDisposable
{
    public TempDirectory()
    {
        Path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "FileDetectorTests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path);
    }

    public string Path { get; }

    public string CreateFile(string relativePath, string content)
    {
        var fullPath = System.IO.Path.Combine(Path, relativePath);
        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(fullPath)!);
        File.WriteAllText(fullPath, content);
        return fullPath;
    }

    public string CreateFileWithSize(string relativePath, long sizeBytes)
    {
        var fullPath = System.IO.Path.Combine(Path, relativePath);
        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(fullPath)!);
        using var stream = new FileStream(fullPath, FileMode.Create, FileAccess.Write, FileShare.None);
        stream.SetLength(sizeBytes);
        return fullPath;
    }

    public void Dispose()
    {
        try
        {
            Directory.Delete(Path, true);
        }
        catch
        {
            // Ignore cleanup failures.
        }
    }
}

public static class TestHarness
{
    public static (AnalyzeDirectoryHandler Handler, SnapshotStore Store, SnapshotStoreOptions StoreOptions) CreateHandler(
        string snapshotRoot,
        DirectoryScanOptions? scanOptions = null)
    {
        var storeOptions = new SnapshotStoreOptions(snapshotRoot);
        var store = new SnapshotStore(storeOptions, NullLogger<SnapshotStore>.Instance);
        var handler = new AnalyzeDirectoryHandler(
            store,
            new SnapshotLockManager(),
            new DirectoryScanner(NullLogger<DirectoryScanner>.Instance),
            new PathValidator(),
            storeOptions,
            scanOptions ?? new DirectoryScanOptions(100, 50L * 1024 * 1024, Array.Empty<string>()),
            NullLogger<AnalyzeDirectoryHandler>.Instance);

        return (handler, store, storeOptions);
    }

    public static string SnapshotIdFor(string rootPath)
    {
        var normalized = PathUtilities.NormalizeRootPath(rootPath);
        var bytes = System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(PathUtilities.NormalizeForSnapshotId(normalized)));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }
}
