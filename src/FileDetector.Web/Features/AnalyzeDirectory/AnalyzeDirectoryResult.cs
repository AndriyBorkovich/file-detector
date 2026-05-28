namespace FileDetector.Web.Features.AnalyzeDirectory;

public enum FileChangeStatus
{
    Tracked,
    New,
    Changed,
    Deleted,
    Unchanged
}

public sealed record FileChange(
    string RelativePath,
    long SizeBytes,
    int Version,
    FileChangeStatus Status,
    string HashPrefix);

public sealed record AnalyzeDirectoryResult
{
    public string NormalizedRootPath { get; init; }
    public bool IsInitialSnapshot { get; init; }
    public IReadOnlyList<FileChange> TrackedFiles { get; init; } = Array.Empty<FileChange>();
    public IReadOnlyList<FileChange> NewFiles { get; init; } = Array.Empty<FileChange>();
    public IReadOnlyList<FileChange> ChangedFiles { get; init; } = Array.Empty<FileChange>();
    public IReadOnlyList<FileChange> DeletedFiles { get; init; } = Array.Empty<FileChange>();
    public IReadOnlyList<FileChange> UnchangedFiles { get; init; } = Array.Empty<FileChange>();
    public IReadOnlyList<string> DeletedDirectories { get; init; } = Array.Empty<string>();
    public IReadOnlyList<string> Errors { get; init; } = [];
    public IReadOnlyList<string> Warnings { get; init; } = [];

    public bool HasChanges => NewFiles.Count + ChangedFiles.Count + DeletedFiles.Count + DeletedDirectories.Count > 0;
}
