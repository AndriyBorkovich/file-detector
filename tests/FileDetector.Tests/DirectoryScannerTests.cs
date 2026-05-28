using FileDetector.Web.Features.AnalyzeDirectory;

using Shouldly;

using Microsoft.Extensions.Logging.Abstractions;

namespace FileDetector.Tests;

public sealed class DirectoryScannerTests
{
    [Fact]
    public async Task Scanner_returns_errors_when_file_count_exceeded()
    {
        using var temp = new TempDirectory();
        temp.CreateFile("one.txt", "1");
        temp.CreateFile("two.txt", "2");
        temp.CreateFile("three.txt", "3");

        var scanner = new DirectoryScanner(NullLogger<DirectoryScanner>.Instance);
        var options = new DirectoryScanOptions(2, 50L * 1024 * 1024, Array.Empty<string>());

        var result = await scanner.ScanAsync(temp.Path, options, CancellationToken.None);

        result.Errors.ShouldNotBeEmpty();
    }

    [Fact]
    public async Task Scanner_skips_oversized_files()
    {
        using var temp = new TempDirectory();
        temp.CreateFileWithSize("large.bin", 12);

        var scanner = new DirectoryScanner(NullLogger<DirectoryScanner>.Instance);
        var options = new DirectoryScanOptions(100, 10, Array.Empty<string>());

        var result = await scanner.ScanAsync(temp.Path, options, CancellationToken.None);

        result.Files.ShouldBeEmpty();
        result.Warnings.ShouldContain(warning => warning.Contains("exceeds", StringComparison.OrdinalIgnoreCase));
    }
}
