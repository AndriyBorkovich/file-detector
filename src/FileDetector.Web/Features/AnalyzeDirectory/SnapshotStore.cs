using System.Security.Cryptography;
using System.Text.Json;

using FileDetector.Web.Shared.FileSystem;

namespace FileDetector.Web.Features.AnalyzeDirectory;

public sealed class SnapshotStore(SnapshotStoreOptions options, ILogger<SnapshotStore> logger)
{
    private static readonly JsonSerializerOptions _serializerOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true
    };

    public SnapshotLoadResult TryLoad(string snapshotId)
    {
        var path = GetSnapshotPath(snapshotId);
        if (!File.Exists(path))
        {
            return SnapshotLoadResult.NotFound(path);
        }

        try
        {
            using var stream = File.OpenRead(path);
            var snapshot = JsonSerializer.Deserialize<DirectorySnapshot>(stream, _serializerOptions);
            return snapshot is null
                ? SnapshotLoadResult.Corrupt(path, "Snapshot file could not be read.")
                : SnapshotLoadResult.Success(path, snapshot);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Snapshot load failed: {Path}", path);
            return SnapshotLoadResult.Corrupt(path, ex.Message);
        }
    }

    public async Task<bool> SaveAsync(string snapshotId, DirectorySnapshot snapshot, CancellationToken ct)
    {
        var path = GetSnapshotPath(snapshotId);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);

        var tempPath = path + "." + Guid.NewGuid() + ".tmp";

        try
        {
            await using (var stream = File.Create(tempPath))
            {
                await JsonSerializer.SerializeAsync(stream, snapshot, _serializerOptions, ct);
            }

            File.Move(tempPath, path, true);
            logger.LogInformation("Snapshot saved: {Path}", path);
            return true;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Snapshot save failed: {Path}", path);
            return false;
        }
        finally
        {
            if (File.Exists(tempPath))
            {
                try
                {
                    File.Delete(tempPath);
                }
                catch
                {
                    // Ignore cleanup failures.
                }
            }
        }
    }

    public string GetSnapshotPath(string snapshotId) => Path.Combine(options.SnapshotsRoot, $"{snapshotId}.json");


    public string GetSnapshotId(string normalizedRootPath)
    {
        var normalizedForId = PathUtilities.NormalizeForSnapshotId(normalizedRootPath);
        var bytes = SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(normalizedForId));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }
}

public sealed record SnapshotStoreOptions(string SnapshotsRoot);

public sealed record SnapshotLoadResult(string Path, DirectorySnapshot Snapshot, bool IsCorrupt, string Error)
{
    public static SnapshotLoadResult NotFound(string path) => new(path, null, false, null);
    public static SnapshotLoadResult Success(string path, DirectorySnapshot snapshot) => new(path, snapshot, false, null);
    public static SnapshotLoadResult Corrupt(string path, string error) => new(path, null, true, error);
}
