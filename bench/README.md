# bench: scenes saved by the Unity editor

`MakeScenes.cs` is an editor script for Unity `6000.3`. It saves one correct scene and one scene per defect. Files under `bench/` are not compiled by dotnet. The script was run with Unity 6000.3.27f1: the validator passed the correct scene and reported only the intended rule in each of the other four. The scenes under `tests/fixtures/scenes/` are written by hand for the unit tests; they are not saved by Unity.

## How to run it

1. Set Project Settings > Editor > Asset Serialization > Mode to `Force Text`.
2. Copy `BenchMarker.cs` and `BenchDeleted.cs` to `Assets/Bench/` and `MakeScenes.cs` to `Assets/Editor/`. Wait for the compile.
3. Run the menu item `Tools > Scene Validator > Make Scenes`.
4. The scenes are saved in `Assets/Scenes/Bench/`.

## How each defect is provoked

| Scene | Defect | How |
|---|---|---|
| `correct.unity` | none | layer 0, a `Rigidbody` with a `BoxCollider`, and a `BenchMarker` script that stays in the project |
| `usv001-missing-script.unity` | `USV001` | the `m_Script` property of a `BenchMarker` component is set to null through `SerializedObject`, which saves `fileID: 0` |
| `usv002-unknown-guid.unity` | `USV002` | the scene references `BenchDeleted.cs`, and the script deletes that file after saving |
| `usv003-unnamed-layer.unity` | `USV003` | the object is put on layer 9, which has no name in a new project |
| `usv004-rigidbody-no-collider.unity` | `USV004` | a `Rigidbody` without any collider |

## Deleting a script keeps its GUID

Deleting a script does not remove the reference from a scene that was saved before: the scene keeps the script GUID. The validator then finds a GUID that no `.meta` file has, so it reports `USV002`, not `USV001`. `USV001` is only for a script reference whose `fileID` is 0.

## Validating them

```
dotnet run --project cli -- --project <UnityProject> --limits limits.json --json report.json
```

with `limits.json` set to `{"USV001":0,"USV002":0,"USV003":0,"USV004":0}`. Keep the correct scene and each defect scene in different runs with `--scene` when a single verdict per scene is needed.
