using FileDetector.Web.Shared.FileSystem;
using FileDetector.Web.Shared.Validation;

namespace FileDetector.Web.Features.AnalyzeDirectory;

public sealed class AnalyzeDirectoryHandler(
    SnapshotStore snapshotStore,
    SnapshotLockManager lockManager,
    DirectoryScanner scanner,
    PathValidator validator,
    SnapshotStoreOptions snapshotOptions,
    DirectoryScanOptions scanOptions,
    ILogger<AnalyzeDirectoryHandler> logger)
{
    private readonly DirectoryScanOptions _scanOptions = scanOptions;

    public async Task<AnalyzeDirectoryResult> HandleAsync(AnalyzeDirectoryCommand command, CancellationToken ct)
    {
        var validation = validator.Validate(command.RootPath);
        if (validation.Errors.Count > 0 || validation.NormalizedPath is null)
        {
            return new AnalyzeDirectoryResult
            {
                Errors = validation.Errors
            };
        }

        var normalizedRoot = validation.NormalizedPath;
        var snapshotId = snapshotStore.GetSnapshotId(normalizedRoot);

        using var _ = await lockManager.AcquireAsync(snapshotId, ct);

        var warnings = new List<string>();
        var errors = new List<string>();

        var loadResult = snapshotStore.TryLoad(snapshotId);
        DirectorySnapshot existingSnapshot = null;

        if (loadResult.IsCorrupt)
        {
            warnings.Add($"Snapshot file was corrupt and will be recreated. {loadResult.Error}");
        }
        else
        {
            existingSnapshot = loadResult.Snapshot;
            if (existingSnapshot is not null)
            {
                existingSnapshot.Files = existingSnapshot.Files
                    .ToDictionary(pair => pair.Key, pair => pair.Value, PathUtilities.PathComparer);
                existingSnapshot.Directories = new HashSet<string>(existingSnapshot.Directories, PathUtilities.PathComparer);
            }
        }

        var excludedDirectories = new List<string>();
        if (PathUtilities.IsSubPathOf(snapshotOptions.SnapshotsRoot, normalizedRoot))
        {
            excludedDirectories.Add(snapshotOptions.SnapshotsRoot);
        }

        var scanOptions = _scanOptions with { ExcludedDirectories = excludedDirectories };
        var scanResult = await scanner.ScanAsync(normalizedRoot, scanOptions, ct);

        warnings.AddRange(scanResult.Warnings);
        errors.AddRange(scanResult.Errors);

        if (errors.Count > 0)
        {
            return new AnalyzeDirectoryResult
            {
                NormalizedRootPath = normalizedRoot,
                Errors = errors,
                Warnings = warnings
            };
        }

        var now = DateTimeOffset.UtcNow;

        if (existingSnapshot is null)
        {
            var snapshot = new DirectorySnapshot
            {
                RootPath = normalizedRoot,
                CreatedAtUtc = now,
                UpdatedAtUtc = now,
                Files = scanResult.Files.Values.ToDictionary(
                    file => file.RelativePath,
                    file => new FileSnapshot
                    {
                        RelativePath = file.RelativePath,
                        SizeBytes = file.SizeBytes,
                        Sha256 = file.Sha256,
                        Version = 1,
                        LastSeenAtUtc = now
                    },
                    PathUtilities.PathComparer),
                Directories = new HashSet<string>(scanResult.Directories, PathUtilities.PathComparer)
            };

            var saved = await snapshotStore.SaveAsync(snapshotId, snapshot, ct);
            if (!saved)
            {
                warnings.Add("Snapshot could not be saved. The next run may not reflect this analysis.");
            }

            var tracked = snapshot.Files.Values
                .OrderBy(file => file.RelativePath, StringComparer.OrdinalIgnoreCase)
                .Select(file => new FileChange(file.RelativePath, file.SizeBytes, file.Version, FileChangeStatus.Tracked, HashPrefix(file.Sha256)))
                .ToList();

            logger.LogInformation("Initial snapshot created for {Root} with {FileCount} files", normalizedRoot, tracked.Count);

            return new AnalyzeDirectoryResult
            {
                NormalizedRootPath = normalizedRoot,
                IsInitialSnapshot = true,
                TrackedFiles = tracked,
                Warnings = warnings
            };
        }

        var newFiles = new List<FileChange>();
        var changedFiles = new List<FileChange>();
        var unchangedFiles = new List<FileChange>();
        var deletedFiles = new List<FileChange>();

        var updatedFiles = new Dictionary<string, FileSnapshot>(PathUtilities.PathComparer);

        foreach (var entry in scanResult.Files.Values)
        {
            if (!existingSnapshot.Files.TryGetValue(entry.RelativePath, out var existingFile))
            {
                var newSnapshot = new FileSnapshot
                {
                    RelativePath = entry.RelativePath,
                    SizeBytes = entry.SizeBytes,
                    Sha256 = entry.Sha256,
                    Version = 1,
                    LastSeenAtUtc = now
                };

                updatedFiles[entry.RelativePath] = newSnapshot;
                newFiles.Add(new FileChange(entry.RelativePath, entry.SizeBytes, 1, FileChangeStatus.New, HashPrefix(entry.Sha256)));
                continue;
            }

            if (!entry.Sha256.Equals(existingFile.Sha256, StringComparison.OrdinalIgnoreCase))
            {
                var nextVersion = existingFile.Version + 1;
                existingFile.Sha256 = entry.Sha256;
                existingFile.SizeBytes = entry.SizeBytes;
                existingFile.Version = nextVersion;
                existingFile.LastSeenAtUtc = now;
                updatedFiles[entry.RelativePath] = existingFile;
                changedFiles.Add(new FileChange(entry.RelativePath, entry.SizeBytes, nextVersion, FileChangeStatus.Changed, HashPrefix(entry.Sha256)));
                continue;
            }

            existingFile.LastSeenAtUtc = now;
            updatedFiles[entry.RelativePath] = existingFile;
            unchangedFiles.Add(new FileChange(entry.RelativePath, entry.SizeBytes, existingFile.Version, FileChangeStatus.Unchanged, HashPrefix(entry.Sha256)));
        }

        foreach (var existing in existingSnapshot.Files.Values)
        {
            if (!updatedFiles.ContainsKey(existing.RelativePath))
            {
                deletedFiles.Add(new FileChange(existing.RelativePath, existing.SizeBytes, existing.Version, FileChangeStatus.Deleted, HashPrefix(existing.Sha256)));
            }
        }

        var deletedDirectories = existingSnapshot.Directories
            .Where(dir => !scanResult.Directories.Contains(dir))
            .OrderBy(dir => dir, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var updatedSnapshot = new DirectorySnapshot
        {
            RootPath = normalizedRoot,
            CreatedAtUtc = existingSnapshot.CreatedAtUtc,
            UpdatedAtUtc = now,
            Files = updatedFiles,
            Directories = new HashSet<string>(scanResult.Directories, PathUtilities.PathComparer)
        };

        var updatedSaved = await snapshotStore.SaveAsync(snapshotId, updatedSnapshot, ct);
        if (!updatedSaved)
        {
            warnings.Add("Snapshot could not be saved. The next run may not reflect this analysis.");
        }

        logger.LogInformation("Analysis complete for {Root}: {New} new, {Changed} changed, {Deleted} deleted", normalizedRoot, newFiles.Count, changedFiles.Count, deletedFiles.Count);

        return new AnalyzeDirectoryResult
        {
            NormalizedRootPath = normalizedRoot,
            NewFiles = newFiles.OrderBy(file => file.RelativePath, StringComparer.OrdinalIgnoreCase).ToList(),
            ChangedFiles = changedFiles.OrderBy(file => file.RelativePath, StringComparer.OrdinalIgnoreCase).ToList(),
            DeletedFiles = deletedFiles.OrderBy(file => file.RelativePath, StringComparer.OrdinalIgnoreCase).ToList(),
            UnchangedFiles = unchangedFiles.OrderBy(file => file.RelativePath, StringComparer.OrdinalIgnoreCase).ToList(),
            DeletedDirectories = deletedDirectories,
            Warnings = warnings
        };
    }

    private static string HashPrefix(string hash) => string.IsNullOrWhiteSpace(hash) ? null : hash[..Math.Min(hash.Length, 12)];
}
