using System.Security.Cryptography;

using FileDetector.Web.Shared.FileSystem;

namespace FileDetector.Web.Features.AnalyzeDirectory;

public sealed class DirectoryScanner(ILogger<DirectoryScanner> logger)
{
    public async Task<DirectoryScanResult> ScanAsync(string rootPath, DirectoryScanOptions options, CancellationToken ct)
    {
        var errors = new List<string>();
        var warnings = new List<string>();
        var files = new Dictionary<string, FileScan>(PathUtilities.PathComparer);
        var directories = new HashSet<string>(PathUtilities.PathComparer);
        var normalizedRoot = PathUtilities.NormalizeRootPath(rootPath);

        var excluded = new HashSet<string>(options.ExcludedDirectories.Select(PathUtilities.NormalizeRootPath),
            PathUtilities.PathComparer);

        var stack = new Stack<string>();
        stack.Push(normalizedRoot);

        var fileCount = 0;

        while (stack.Count > 0)
        {
            ct.ThrowIfCancellationRequested();
            var current = stack.Pop();

            if (IsExcluded(current, excluded))
            {
                continue;
            }

            if (!PathUtilities.PathComparer.Equals(current, normalizedRoot))
            {
                var relativeDir = PathUtilities.NormalizeRelativePath(normalizedRoot, current);
                directories.Add(relativeDir);
            }

            IEnumerable<string> entries;
            try
            {
                entries = Directory.EnumerateFileSystemEntries(current);
            }
            catch (Exception ex) when (ex is UnauthorizedAccessException or IOException)
            {
                warnings.Add($"Cannot access directory '{PathUtilities.SafeDisplayPath(normalizedRoot, current)}': {ex.Message}");
                logger.LogWarning(ex, "Directory access failed: {Directory}", current);
                continue;
            }

            foreach (var entry in entries)
            {
                ct.ThrowIfCancellationRequested();

                if (IsReparsePoint(entry))
                {
                    warnings.Add($"Skipping reparse point '{PathUtilities.SafeDisplayPath(normalizedRoot, entry)}'.");
                    continue;
                }

                if (Directory.Exists(entry))
                {
                    stack.Push(entry);
                    continue;
                }

                if (!File.Exists(entry))
                {
                    continue;
                }

                fileCount++;
                if (fileCount > options.MaxFileCount)
                {
                    errors.Add($"Directory exceeds the max file count of {options.MaxFileCount}.");
                    logger.LogWarning("Max file count exceeded for {Root}", normalizedRoot);
                    return new DirectoryScanResult(normalizedRoot, files, directories, errors, warnings);
                }

                var fileInfo = GetFileInfo(entry, warnings, normalizedRoot);
                if (fileInfo is null)
                {
                    continue;
                }

                if (fileInfo.Length > options.MaxFileBytes)
                {
                    warnings.Add($"Skipping '{PathUtilities.SafeDisplayPath(normalizedRoot, entry)}' because it exceeds {options.MaxFileBytes} bytes.");
                    continue;
                }

                var relativePath = PathUtilities.NormalizeRelativePath(normalizedRoot, fileInfo.FullName);
                var hash = await ComputeHashAsync(fileInfo.FullName, warnings, normalizedRoot, ct);
                if (hash is null)
                {
                    continue;
                }

                files[relativePath] = new FileScan(fileInfo.FullName, relativePath, fileInfo.Length, hash);
            }
        }

        logger.LogInformation("Scanned {FileCount} files and {DirectoryCount} directories for {Root}",
            files.Count, directories.Count, normalizedRoot);

        return new DirectoryScanResult(normalizedRoot, files, directories, errors, warnings);
    }

    private static bool IsExcluded(string directory, HashSet<string> excluded)
    {
        foreach (var excludedDir in excluded)
        {
            if (PathUtilities.IsSubPathOf(directory, excludedDir))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsReparsePoint(string path)
    {
        try
        {
            var attributes = File.GetAttributes(path);
            return attributes.HasFlag(FileAttributes.ReparsePoint);
        }
        catch
        {
            return true;
        }
    }

    private static FileInfo GetFileInfo(string fullPath, List<string> warnings, string root)
    {
        try
        {
            return new FileInfo(fullPath);
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or IOException)
        {
            warnings.Add($"Cannot access file '{PathUtilities.SafeDisplayPath(root, fullPath)}': {ex.Message}");
            return null;
        }
    }

    private static async Task<string> ComputeHashAsync(string fullPath, List<string> warnings, string root, CancellationToken ct)
    {
        try
        {
            await using var stream = new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, 8192, true);
            var hashBytes = await SHA256.HashDataAsync(stream, ct);
            return Convert.ToHexString(hashBytes);
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or IOException)
        {
            warnings.Add($"Cannot read file '{PathUtilities.SafeDisplayPath(root, fullPath)}': {ex.Message}");
            return null;
        }
    }
}
