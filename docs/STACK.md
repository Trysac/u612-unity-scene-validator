# Stack

## Used

| Tool | Why |
|---|---|
| .NET 10 (`net10.0`) + C# 14 | Target framework from the project files; nullable reference types are enabled. |
| xUnit | Unit tests in `tests/`. |
| FsCheck.Xunit | Present in the test project references and test output. |
| NuGet lock files | `src/packages.lock.json` and `tests/packages.lock.json` pin resolved packages. |

## Discarded

| Tool | Why not |
|---|---|
| UnityEngine | Not referenced; validation works on scene text. |
| General-purpose YAML parser | Not used; the internal parser handles only the Unity YAML subset. |
| Binary scene serialization, prefab expansion, repairs | Out of scope. |
