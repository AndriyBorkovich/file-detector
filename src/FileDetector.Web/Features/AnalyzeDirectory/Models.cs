using FileDetector.Web.Shared.FileSystem;

namespace FileDetector.Web.Features.AnalyzeDirectory;

public sealed class DirectorySnapshot
{
    public string RootPath { get; init; } = string.Empty;
    public DateTimeOffset CreatedAtUtc { get; init; }
    public DateTimeOffset UpdatedAtUtc { get; set; }
    public Dictionary<string, FileSnapshot> Files { get; set; } = new(PathUtilities.PathComparer);
    public HashSet<string> Directories { get; set; } = new(PathUtilities.PathComparer);
}

public sealed class FileSnapshot
{
    public string RelativePath { get; init; } = string.Empty;
    public long SizeBytes { get; set; }
    public string Sha256 { get; set; } = string.Empty;
    public int Version { get; set; }
    public DateTimeOffset LastSeenAtUtc { get; set; }
}

public sealed record DirectoryScanOptions(int MaxFileCount, long MaxFileBytes, IReadOnlyList<string> ExcludedDirectories);

public sealed record FileScan(string FullPath, string RelativePath, long SizeBytes, string Sha256);

public sealed record DirectoryScanResult(
    string NormalizedRootPath,
    IReadOnlyDictionary<string, FileScan> Files,
    IReadOnlySet<string> Directories,
    IReadOnlyList<string> Errors,
    IReadOnlyList<string> Warnings);
