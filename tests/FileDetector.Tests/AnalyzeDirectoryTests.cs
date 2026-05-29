using FileDetector.Web.Features.AnalyzeDirectory;
using FileDetector.Web.Shared.FileSystem;

using Shouldly;

namespace FileDetector.Tests;

public sealed class AnalyzeDirectoryTests
{
    [Fact]
    public async Task Initial_run_creates_snapshot_with_version_one()
    {
        using var temp = new TempDirectory();
        temp.CreateFile("alpha.txt", "hello");

        var (handler, store, _) = TestHarness.CreateHandler(System.IO.Path.Combine(temp.Path, "snapshots"));

        var result = await handler.HandleAsync(new AnalyzeDirectoryCommand(temp.Path), CancellationToken.None);

        result.IsInitialSnapshot.ShouldBeTrue();
        result.TrackedFiles.Count.ShouldBe(1);
        result.TrackedFiles[0].Version.ShouldBe(1);

        var snapshotId = store.GetSnapshotId(PathUtilities.NormalizeRootPath(temp.Path));
        File.Exists(store.GetSnapshotPath(snapshotId)).ShouldBeTrue();
    }

    [Fact]
    public async Task Second_run_with_no_changes_reports_unchanged()
    {
        using var temp = new TempDirectory();
        temp.CreateFile("alpha.txt", "hello");

        var (handler, _, _) = TestHarness.CreateHandler(System.IO.Path.Combine(temp.Path, "snapshots"));

        _ = await handler.HandleAsync(new AnalyzeDirectoryCommand(temp.Path), CancellationToken.None);
        var second = await handler.HandleAsync(new AnalyzeDirectoryCommand(temp.Path), CancellationToken.None);

        second.IsInitialSnapshot.ShouldBeFalse();
        second.HasChanges.ShouldBeFalse();
        second.UnchangedFiles.Count.ShouldBe(1);
        second.UnchangedFiles[0].Version.ShouldBe(1);
    }

    [Fact]
    public async Task New_file_is_detected_with_version_one()
    {
        using var temp = new TempDirectory();
        temp.CreateFile("alpha.txt", "hello");

        var (handler, _, _) = TestHarness.CreateHandler(System.IO.Path.Combine(temp.Path, "snapshots"));

        _ = await handler.HandleAsync(new AnalyzeDirectoryCommand(temp.Path), CancellationToken.None);
        temp.CreateFile("beta.txt", "new");

        var result = await handler.HandleAsync(new AnalyzeDirectoryCommand(temp.Path), CancellationToken.None);

        result.NewFiles.ShouldContain(file => file.RelativePath == "beta.txt" && file.Version == 1);
    }

    [Fact]
    public async Task Changed_file_increments_version()
    {
        using var temp = new TempDirectory();
        var path = temp.CreateFile("alpha.txt", "hello");

        var (handler, _, _) = TestHarness.CreateHandler(System.IO.Path.Combine(temp.Path, "snapshots"));

        _ = await handler.HandleAsync(new AnalyzeDirectoryCommand(temp.Path), CancellationToken.None);
        File.WriteAllText(path, "hello world");

        var result = await handler.HandleAsync(new AnalyzeDirectoryCommand(temp.Path), CancellationToken.None);

        result.ChangedFiles.ShouldContain(file => file.RelativePath == "alpha.txt" && file.Version == 2);
    }

    [Fact]
    public async Task Timestamp_only_change_does_not_increment_version()
    {
        using var temp = new TempDirectory();
        var path = temp.CreateFile("alpha.txt", "hello");

        var (handler, _, _) = TestHarness.CreateHandler(System.IO.Path.Combine(temp.Path, "snapshots"));

        _ = await handler.HandleAsync(new AnalyzeDirectoryCommand(temp.Path), CancellationToken.None);
        File.SetLastWriteTimeUtc(path, DateTime.UtcNow.AddMinutes(10));

        var result = await handler.HandleAsync(new AnalyzeDirectoryCommand(temp.Path), CancellationToken.None);

        result.UnchangedFiles.ShouldContain(file => file.RelativePath == "alpha.txt" && file.Version == 1);
    }

    [Fact]
    public async Task Deleted_file_is_detected()
    {
        using var temp = new TempDirectory();
        var path = temp.CreateFile("alpha.txt", "hello");

        var (handler, _, _) = TestHarness.CreateHandler(System.IO.Path.Combine(temp.Path, "snapshots"));

        _ = await handler.HandleAsync(new AnalyzeDirectoryCommand(temp.Path), CancellationToken.None);
        File.Delete(path);

        var result = await handler.HandleAsync(new AnalyzeDirectoryCommand(temp.Path), CancellationToken.None);

        result.DeletedFiles.ShouldContain(file => file.RelativePath == "alpha.txt");
    }

    [Fact]
    public async Task Deleted_subdirectory_is_detected()
    {
        using var temp = new TempDirectory();
        temp.CreateFile(System.IO.Path.Combine("subdir", "alpha.txt"), "hello");

        var (handler, _, _) = TestHarness.CreateHandler(System.IO.Path.Combine(temp.Path, "snapshots"));

        _ = await handler.HandleAsync(new AnalyzeDirectoryCommand(temp.Path), CancellationToken.None);
        Directory.Delete(System.IO.Path.Combine(temp.Path, "subdir"), true);

        var result = await handler.HandleAsync(new AnalyzeDirectoryCommand(temp.Path), CancellationToken.None);

        result.DeletedDirectories.ShouldContain(dir => dir == "subdir");
    }

    [Fact]
    public async Task Oversized_file_is_reported_as_warning()
    {
        using var temp = new TempDirectory();
        temp.CreateFileWithSize("large.bin", 12);

        var scanOptions = new DirectoryScanOptions(100, 10, Array.Empty<string>());
        var (handler, _, _) = TestHarness.CreateHandler(System.IO.Path.Combine(temp.Path, "snapshots"), scanOptions);

        var result = await handler.HandleAsync(new AnalyzeDirectoryCommand(temp.Path), CancellationToken.None);

        result.Warnings.ShouldContain(warning => warning.Contains("exceeds", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task Exceeding_file_count_returns_error()
    {
        using var temp = new TempDirectory();
        temp.CreateFile("one.txt", "1");
        temp.CreateFile("two.txt", "2");
        temp.CreateFile("three.txt", "3");

        var scanOptions = new DirectoryScanOptions(2, 50L * 1024 * 1024, Array.Empty<string>());
        var (handler, _, _) = TestHarness.CreateHandler(System.IO.Path.Combine(temp.Path, "snapshots"), scanOptions);

        var result = await handler.HandleAsync(new AnalyzeDirectoryCommand(temp.Path), CancellationToken.None);

        result.Errors.ShouldNotBeEmpty();
    }

    [Fact]
    public async Task Corrupt_snapshot_is_handled_gracefully()
    {
        using var temp = new TempDirectory();
        temp.CreateFile("alpha.txt", "hello");

        var snapshotRoot = System.IO.Path.Combine(temp.Path, "snapshots");
        var (handler, store, _) = TestHarness.CreateHandler(snapshotRoot);

        var snapshotId = store.GetSnapshotId(PathUtilities.NormalizeRootPath(temp.Path));
        Directory.CreateDirectory(snapshotRoot);
        File.WriteAllText(store.GetSnapshotPath(snapshotId), "not json");

        var result = await handler.HandleAsync(new AnalyzeDirectoryCommand(temp.Path), CancellationToken.None);

        result.IsInitialSnapshot.ShouldBeTrue();
        result.Warnings.ShouldContain(warning => warning.Contains("corrupt", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task Relative_paths_use_forward_slashes()
    {
        using var temp = new TempDirectory();
        temp.CreateFile(System.IO.Path.Combine("nested", "alpha.txt"), "hello");

        var (handler, _, _) = TestHarness.CreateHandler(System.IO.Path.Combine(temp.Path, "snapshots"));

        var result = await handler.HandleAsync(new AnalyzeDirectoryCommand(temp.Path), CancellationToken.None);

        result.TrackedFiles.ShouldContain(file => file.RelativePath == "nested/alpha.txt");
    }

    [Fact]
    public async Task Concurrent_runs_do_not_corrupt_snapshot()
    {
        using var temp = new TempDirectory();
        temp.CreateFile("alpha.txt", "hello");

        var snapshotRoot = System.IO.Path.Combine(temp.Path, "snapshots");
        var (handler, store, _) = TestHarness.CreateHandler(snapshotRoot);

        var task1 = handler.HandleAsync(new AnalyzeDirectoryCommand(temp.Path), CancellationToken.None);
        var task2 = handler.HandleAsync(new AnalyzeDirectoryCommand(temp.Path), CancellationToken.None);

        await Task.WhenAll(task1, task2);

        var snapshotId = store.GetSnapshotId(PathUtilities.NormalizeRootPath(temp.Path));
        var load = store.TryLoad(snapshotId);

        load.Snapshot.ShouldNotBeNull();
        load.IsCorrupt.ShouldBeFalse();
    }

    [Fact]
    public async Task Locked_file_is_reported_as_warning()
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        using var temp = new TempDirectory();
        var path = temp.CreateFile("alpha.txt", "hello");

        var (handler, _, _) = TestHarness.CreateHandler(System.IO.Path.Combine(temp.Path, "snapshots"));

        await using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.None);
        var result = await handler.HandleAsync(new AnalyzeDirectoryCommand(temp.Path), CancellationToken.None);

        result.Warnings.ShouldContain(warning => warning.Contains("Cannot read file", StringComparison.OrdinalIgnoreCase));
    }
}
