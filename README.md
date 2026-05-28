# FileDetector

FileDetector is a local-only ASP.NET Core Razor Pages app that compares a directory against the previous snapshot and reports new, changed, and deleted files. Snapshots are persisted as JSON files on disk (no database, no background monitoring).

## Run locally

```bash
cd src/FileDetector.Web
dotnet run
```

Then open the URL shown in the console (typically https://localhost:5001 or http://localhost:5000).

## How to use

1. Enter a local directory path.
2. Click **Analyze**.
3. The app creates or updates a snapshot and shows changes compared to the previous analysis.

Examples:

- Windows: `C:\Users\me\Documents`
- Linux: `/home/me/projects`
- macOS: `/Users/me/projects`

## Snapshot persistence

- Snapshots are stored in the OS user data folder under:
  - Windows: `%LOCALAPPDATA%\DirectoryChangeDetector\snapshots`
  - Linux/macOS: `~/.local/share/DirectoryChangeDetector/snapshots`
- One snapshot per root directory.
- Snapshot file name is the SHA-256 hash of the normalized root path.
- Writes are atomic (write temp file, then move).

## Versioning rules

- Initial scan creates a snapshot and assigns version `1` to each file.
- New files start at version `1`.
- Changed files (content hash differs) increment version by `1`.
- Unchanged files keep their previous version.
- Deleted files and directories are reported on subsequent scans.

## Validation limits

- Path is required, must exist, and must be a readable directory.
- Max 100 files per scan.
- Max 50 MB per file (oversized files are skipped with warnings).
- Reparse points/symlinks are skipped to avoid loops.
- Unreadable or locked files are skipped with warnings.

## Security notes

- This app reads local files. Run it locally or behind authentication.
- Do not expose it publicly without access control.
- Results show relative paths, not full absolute paths.
- File content is never logged.

## Limitations

- Local filesystem only.
- No database.
- Snapshot JSON can be corrupted if manually edited (the app will recreate it).
- Not suitable for huge directories.
- No real-time filesystem monitoring.
- No authentication by default.
- Concurrency protection is in-process only.
- File hashing can be expensive for large files.
- Symlinks/reparse points are skipped conservatively.

## Run tests

```bash
dotnet test tests/FileDetector.Tests/FileDetector.Tests.csproj --configuration Release
```

The xUnit v3 runner uses Microsoft Testing Platform with the new `dotnet test` experience.

Windows PowerShell:

```powershell
dotnet test tests/FileDetector.Tests/FileDetector.Tests.csproj --configuration Release
```

## CI

GitHub Actions runs restore, build (Release), and tests on push and pull requests. See .github/workflows/ci.yml.
