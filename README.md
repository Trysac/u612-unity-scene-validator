# Trysac.UnitySceneValidator

> **Level: L2.** Tested on 2027-01-01 with Unity 6000.3.27f1 with URP, on Windows. CI does not run the engine. Cases, results and limits: [evidence/2027-01-01](evidence/2027-01-01/README.md).

A .NET library that validates Unity scene files in text YAML format without opening the Unity editor. It reads the scene as text, so a CI job can find missing scripts (`USV001`), scripts with unknown GUIDs (`USV002`), unnamed layers (`USV003`), and `Rigidbody` objects without a collider (`USV004`).

## Installation

The package is not published to a registry. Build and add it from the repository:

```bash
dotnet pack src/Library.csproj -c Release -o ./nupkg
dotnet add package Trysac.UnitySceneValidator --version 0.1.0 --source ./nupkg
```

## Usage

```csharp
using System.IO;
using Trysac.UnitySceneValidator;

var options = new SceneValidatorOptions
{
    LayerNames = TagManagerReader.Read(File.ReadAllText("ProjectSettings/TagManager.asset")),
    KnownScriptGuids = MetaIndex.FromDirectory("Assets/Scripts").Guids
};
SceneReport report = SceneValidator.Validate(File.ReadAllText("Assets/Scenes/Main.unity"), options);
foreach (var f in report.Findings) System.Console.WriteLine($"{f.RuleId}: {f.GameObjectPath} ({f.FileId}) {f.Message}");
```

## Command

```bash
dotnet run --project cli -- --project <UnityProject> --limits limits.json --json report.json [--scene <file>]...
```

- Without `--scene` it validates every `*.unity` under `Assets`. `--scene` can be repeated, and a relative path is resolved from the current folder, not from `--project`.
- `limits.json` gives the number of findings allowed per scene for each rule, for example `{"USV001":0,"USV002":0,"USV003":0,"USV004":0}`. A rule without a limit is an error. Findings within a limit are reported as `info`.
- Script GUIDs come from the `.meta` files of `Assets`, `Packages`, `Library/PackageCache` and the packages that `Packages/manifest.json` links with `file:`. Open the project in Unity once before the check: without `Library/PackageCache`, scripts of official packages are reported as `USV002`.
- Deleting a script leaves its GUID in the scene, so it is reported as `USV002`. `USV001` is only a script reference with `fileID: 0`.
- The report follows `schemas/c5-tool-report.v1.schema.json`. A scene outside the project is named by its file name only.

Exit codes: 0 pass, 1 at least one error finding, 2 usage or configuration error, 3 no scene to check.

## Public API

- `SceneValidator.Validate(string sceneText, SceneValidatorOptions options)` returns `SceneReport`. It throws `ArgumentNullException` when `sceneText` is null and `SceneFormatException` with message `the scene is not in text format; use Force Text` when the input is binary or lacks the `%YAML 1.1` header.
- `SceneValidatorOptions` carries `LayerNames` (layer index to name mapping), `KnownScriptGuids` (set of script GUIDs) and `CustomRules` (additional `ISceneRule` implementations).
- `SceneReport` exposes `Findings` in file order and `SkippedPrefabObjects`.
- `Finding` exposes `RuleId`, `GameObjectPath`, `FileId` and `Message`. `GameObjectPath` joins parent names with `/`, for example `Level/Enemies/Orc`.
- `ISceneRule.Validate(GameObjectInfo)` returns findings for one GameObject. `GameObjectInfo` exposes `Name`, `Layer`, `Path`, `FileId` and `Components`; `ComponentInfo` exposes `ClassName`, `FileId`, `ScriptFileId` and `ScriptGuid`.
- `TagManagerReader.Read(string tagManagerText)` parses `ProjectSettings/TagManager.asset` text into a layer index to name mapping.
- `MetaIndex.FromDirectory(string directoryPath)` scans a directory recursively for `.cs.meta` files and exposes the found GUIDs in `Guids`. It throws `ArgumentNullException` for null, `ArgumentException` for empty input and `DirectoryNotFoundException` when the directory does not exist.

Built-in rules: `USV001` for `MonoBehaviour` with `m_Script: {fileID: 0}`; `USV002` for a script GUID not in `KnownScriptGuids` (the finding includes the GUID); `USV003` when a layer has no name (layer 9 produces `layer 9 has no name`); `USV004` for a `Rigidbody` without a collider in the same object or its children.

Limits: the internal parser handles only the YAML subset Unity writes for scene files; it is not a general YAML parser. Binary scenes are rejected. Documents marked `stripped` are skipped and counted in `report.SkippedPrefabObjects`. The library does not reference `UnityEngine`, open the editor, expand prefabs or repair scenes.

## What was tested

The repository tests cover the built-in rules `USV001`–`USV004`, `GameObjectPath` construction, skipping and counting stripped prefab objects, `SceneFormatException` for binary scenes or a missing `%YAML 1.1` header, custom `ISceneRule` rules, `TagManagerReader.Read`, `MetaIndex.FromDirectory`, and the command with its exit codes and report schema.

The scene, `TagManager.asset` and `.cs.meta` inputs are text fixtures written by hand in the documented format. They were not produced by Unity. Apart from the tests, the command was run on five scenes saved by Unity 6000.3.27f1 with `bench/MakeScenes.cs`: the correct one passed, and each of the others gave only its own rule. The usage example is compiled and run by `tests/ReadmeExampleTests.cs`, which contains a copy of the snippet, not a direct extraction of this file.

## What was not tested

No other Unity version was tried, and no scene of a real game was validated. The library operates on text files only. Prefab expansion, repairs and binary scene serialization beyond format detection are out of scope.

## How to verify

```bash
dotnet test Library.sln
```

The tests are deterministic and use no network.

## Security

Security notes: [docs/SECURITY.md](docs/SECURITY.md).

## License

MIT
