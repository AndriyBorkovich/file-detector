using FileDetector.Web.Features.AnalyzeDirectory;

using Shouldly;

using Microsoft.Extensions.Logging.Abstractions;

namespace FileDetector.Tests;

public sealed class SnapshotStoreTests
{
    [Fact]
    public async Task Snapshot_store_saves_and_loads()
    {
        using var temp = new TempDirectory();
        var storeOptions = new SnapshotStoreOptions(System.IO.Path.Combine(temp.Path, "snapshots"));
        var store = new SnapshotStore(storeOptions, NullLogger<SnapshotStore>.Instance);

        var snapshot = new DirectorySnapshot
        {
            RootPath = temp.Path,
            CreatedAtUtc = DateTimeOffset.UtcNow,
            UpdatedAtUtc = DateTimeOffset.UtcNow,
            Files = new Dictionary<string, FileSnapshot>
            {
                ["alpha.txt"] = new FileSnapshot
                {
                    RelativePath = "alpha.txt",
                    SizeBytes = 1,
                    Sha256 = "HASH",
                    Version = 1,
                    LastSeenAtUtc = DateTimeOffset.UtcNow
                }
            },
            Directories = new HashSet<string>()
        };

        var snapshotId = store.GetSnapshotId(temp.Path);
        var saved = await store.SaveAsync(snapshotId, snapshot, CancellationToken.None);

        saved.ShouldBeTrue();

        var loaded = store.TryLoad(snapshotId);

        loaded.Snapshot.ShouldNotBeNull();
        loaded.Snapshot!.Files.ShouldContainKey("alpha.txt");
    }

    [Fact]
    public void Corrupt_snapshot_is_reported()
    {
        using var temp = new TempDirectory();
        var storeOptions = new SnapshotStoreOptions(System.IO.Path.Combine(temp.Path, "snapshots"));
        var store = new SnapshotStore(storeOptions, NullLogger<SnapshotStore>.Instance);

        var snapshotId = store.GetSnapshotId(temp.Path);
        Directory.CreateDirectory(storeOptions.SnapshotsRoot);
        File.WriteAllText(store.GetSnapshotPath(snapshotId), "invalid json");

        var loaded = store.TryLoad(snapshotId);

        loaded.IsCorrupt.ShouldBeTrue();
        loaded.Snapshot.ShouldBeNull();
    }
}
