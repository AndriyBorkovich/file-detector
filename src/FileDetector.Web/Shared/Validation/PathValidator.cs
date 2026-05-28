using FileDetector.Web.Shared.FileSystem;

namespace FileDetector.Web.Shared.Validation;

public sealed class PathValidationResult
{
    public string? NormalizedPath { get; set; }
    public List<string> Errors { get; init; } = new();
}

public sealed class PathValidator
{
    public PathValidationResult Validate(string? path)
    {
        var result = new PathValidationResult();

        if (string.IsNullOrWhiteSpace(path))
        {
            result.Errors.Add("Directory path is required.");
            return result;
        }

        string normalized;
        try
        {
            normalized = PathUtilities.NormalizeRootPath(path);
        }
        catch (Exception ex)
        {
            result.Errors.Add($"Path is invalid: {ex.Message}");
            return result;
        }

        if (!Directory.Exists(normalized))
        {
            result.Errors.Add("Path does not exist.");
            return result;
        }

        try
        {
            var attributes = File.GetAttributes(normalized);
            if (!attributes.HasFlag(FileAttributes.Directory))
            {
                result.Errors.Add("Path is not a directory.");
                return result;
            }
        }
        catch (Exception ex)
        {
            result.Errors.Add($"Path could not be accessed: {ex.Message}");
            return result;
        }

        try
        {
            _ = Directory.EnumerateFileSystemEntries(normalized).Take(1).ToArray();
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or IOException)
        {
            result.Errors.Add($"Directory is not readable: {ex.Message}");
            return result;
        }

        result.NormalizedPath = normalized;
        return result;
    }
}
