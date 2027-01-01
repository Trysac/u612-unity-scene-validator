# Testing

## Running

```sh
dotnet test Library.sln
```

## Policy

Tests are deterministic, use no network and do not depend on the Unity editor. They exercise the public API and assert returned values and thrown exceptions. The README usage example is executed by `ReadmeExampleTests.cs` as written.

## Tiers

The tests are a single local tier run by `dotnet test`; they require no external tool, download or remote service.

## Layout

Test files live in `tests/` in the namespace `Trysac.UnitySceneValidator.Tests`:

- `SceneValidatorTests.cs` — `SceneValidator.Validate`, built-in rules `USV001`–`USV004`, `GameObjectPath` construction, stripped prefab skipping and counting, `SceneFormatException`, and custom `ISceneRule` rules.
- `TagManagerReaderTests.cs` — `TagManagerReader.Read` and layer name parsing.
- `MetaIndexTests.cs` — `MetaIndex.FromDirectory`, `.cs.meta` GUID scanning, and argument/directory errors.
- `ToolRunnerTests.cs` — the command: limits, project index with linked packages, report contents, exit codes 0–3, and one launch of the real executable.
- `ReadmeExampleTests.cs` — the README usage example.

The test project is `tests/Library.Tests.csproj` and uses xUnit; the project references FsCheck.Xunit.
