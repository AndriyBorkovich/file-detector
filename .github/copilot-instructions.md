# FileDetector Copilot Instructions

This repository is a local-only ASP.NET Core Razor Pages app that compares directory snapshots without using a database.

## Project Context

- Solution: FileDetector
- Web app: src/FileDetector.Web (Razor Pages)
- Tests: tests/FileDetector.Tests (xUnit v3)
- Snapshots: JSON files under the OS user data folder (LocalApplicationData/DirectoryChangeDetector/snapshots)
- Architecture: vertical slice under src/FileDetector.Web/Features

## Core Rules

- Do not add a database or background monitoring (no FileSystemWatcher).
- Use SHA-256 content hashes for change detection.
- Keep feature logic in its slice; avoid cross-feature dependencies.
- Prefer relative paths in persisted snapshots and UI output.
- Log metadata only; never log file contents.

## Testing

- Prefer `dotnet test` for running tests.
- If `dotnet test` fails with MTP opt-in errors, update global.json per .github/instructions/testing.instructions.md.
