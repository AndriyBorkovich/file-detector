using FileDetector.Web.Shared.FileSystem;

using Shouldly;

namespace FileDetector.Tests;

public sealed class PathUtilitiesTests
{
    [Fact]
    public void NormalizeRootPath_preserves_root_directory()
    {
        var root = Path.GetPathRoot(Path.GetTempPath());
        root.ShouldNotBeNullOrWhiteSpace();

        var normalized = PathUtilities.NormalizeRootPath(root!);

        normalized.ShouldBe(root);
    }
}
