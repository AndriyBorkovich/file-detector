---
description: "Use when editing C# code, Razor Page models, or project files in this solution."
applyTo: "**/*.{cs,csproj}"
---

# FileDetector .NET Guidelines

- Use Razor Pages under src/FileDetector.Web/Features (pages live in Features, not Pages).
- Keep vertical slice boundaries: Features/AnalyzeDirectory contains its handler, models, and page.
- Use OS-aware path comparisons via PathUtilities.PathComparer.
- Persist snapshots as JSON with atomic writes (temp file then move).
- Use streaming SHA-256 hashing; do not load full files into memory.
- Enforce scan limits: max 100 files, max 50 MB per file.
- Prefer async APIs with CancellationToken.
