---
description: "Use when running or documenting tests. Prefer dotnet test commands in this workspace."
applyTo: "**/*.{md,yml,yaml}"
---

# Test Command Preference

- Use `dotnet test` to run tests (avoid `dotnet msbuild -t:Test`).
- If `dotnet test` fails due to Microsoft Testing Platform opt-in, update `global.json` to include:

```json
{
  "test": {
    "runner": "Microsoft.Testing.Platform"
  }
}
```
