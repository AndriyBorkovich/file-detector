using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace FileDetector.Web.Features.AnalyzeDirectory;

public sealed class AnalyzeDirectoryPageModel(AnalyzeDirectoryHandler handler) : PageModel
{
    [BindProperty]
    public string RootPath { get; set; }

    public AnalyzeDirectoryResult Result { get; private set; }

    public async Task<IActionResult> OnPostAsync(CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(RootPath))
        {
            ModelState.AddModelError(nameof(RootPath), "Directory path is required.");
            return Page();
        }

        Result = await handler.HandleAsync(new AnalyzeDirectoryCommand(RootPath), ct);

        foreach (var error in Result.Errors)
        {
            ModelState.AddModelError(string.Empty, error);
        }

        return Page();
    }

    public static string FormatBytes(long bytes)
    {
        string[] sizes = ["B", "KB", "MB", "GB"];
        var order = 0;
        var value = (double)bytes;

        while (value >= 1024 && order < sizes.Length - 1)
        {
            order++;
            value /= 1024;
        }

        return $"{value:0.##} {sizes[order]}";
    }
}
