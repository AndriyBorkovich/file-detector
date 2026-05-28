---
description: "Use when editing CI workflows or build/test automation."
applyTo: ".github/workflows/*.yml"
---

# CI Guidelines

- Use `dotnet test` to run the test project.
- Keep build configuration Release in CI.
- Target the latest stable .NET SDK (currently 10.0.x).
