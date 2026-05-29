namespace FileDetector.Web.Shared.FileSystem;

public static class PathUtilities
{
    public static StringComparer PathComparer => OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;

    public static string NormalizeRootPath(string path)
    {
        var fullPath = Path.GetFullPath(path);
        var root = Path.GetPathRoot(fullPath);
        if (!string.IsNullOrWhiteSpace(root) && PathComparer.Equals(fullPath, root))
        {
            return root;
        }

        return fullPath.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
    }

    public static string NormalizeRelativePath(string rootPath, string fullPath)
    {
        var relativePath = Path.GetRelativePath(rootPath, fullPath);
        return NormalizeRelativePath(relativePath);
    }

    public static string NormalizeRelativePath(string relativePath)
    {
        return relativePath.Replace('\\', '/');
    }

    public static string NormalizeForSnapshotId(string normalizedRootPath)
    {
        return OperatingSystem.IsWindows()
            ? normalizedRootPath.ToUpperInvariant()
            : normalizedRootPath;
    }

    public static bool IsSubPathOf(string candidate, string root)
    {
        var normalizedCandidate = NormalizeRootPath(candidate);
        var normalizedRoot = NormalizeRootPath(root);

        if (PathComparer.Equals(normalizedCandidate, normalizedRoot))
        {
            return true;
        }

        var comparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        var rootWithSeparator = normalizedRoot.EndsWith(Path.DirectorySeparatorChar)
             ? normalizedRoot
             : normalizedRoot + Path.DirectorySeparatorChar;
         return normalizedCandidate.StartsWith(rootWithSeparator, comparison);
    }

    public static string SafeDisplayPath(string root, string fullPath)
    {
        try
        {
            if (IsSubPathOf(fullPath, root))
            {
                return NormalizeRelativePath(root, fullPath);
            }
        }
        catch
        {
            // Fallback to full path if normalization fails.
        }

        return fullPath;
    }
}
