# Trysac.UnitySceneValidator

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

The repository tests cover the built-in rules `USV001`–`USV004`, `GameObjectPath` construction, skipping and counting stripped prefab objects, `SceneFormatException` for binary scenes or a missing `%YAML 1.1` header, custom `ISceneRule` rules, `TagManagerReader.Read`, and `MetaIndex.FromDirectory`.

The scene, `TagManager.asset` and `.cs.meta` inputs are text fixtures written by hand in the documented format. They were not produced by Unity. The usage example is compiled and run by `tests/ReadmeExampleTests.cs`, which contains a copy of the snippet, not a direct extraction of this file.

## What was not tested

The Unity editor was never run, and no scene file saved by Unity was validated. The library operates on text files only. Prefab expansion, repairs and binary scene serialization beyond format detection are out of scope.

## How to verify

```bash
dotnet test Library.sln
```

The tests are deterministic and use no network.

## Security

Security notes: [docs/SECURITY.md](docs/SECURITY.md).

## License

MIT
