# Project record

## Objective

Validates Unity scene files from text without the editor: missing scripts, unnamed layers and physics objects without a collider.

## Scope

The library validates Unity scene files in text YAML format without the Unity editor. It implements built-in rules `USV001` (missing script), `USV002` (unknown script GUID), `USV003` (unnamed layer) and `USV004` (`Rigidbody` without a collider in the same object or its children); supports custom rules through `ISceneRule`; reads layer names from `ProjectSettings/TagManager.asset` through `TagManagerReader`; and indexes script GUIDs from `.cs.meta` files through `MetaIndex`. It has no runtime dependencies and does not reference `UnityEngine`.

The `unity-scene-validator` command validates the scenes of a project against a limits file and writes a `tool-report.v1` JSON report.

Out of scope: opening the Unity editor, prefab expansion, repairs and binary scene serialization beyond format detection.

## Timeline

| Date | Event                                                 |
| ---- | ----------------------------------------------------- |
| 2026 | Repository created from the factory utility template. |

## Effort metrics

Measured values only; a value that has not been measured stays "pending measurement".

| Metric                  | Value               |
| ----------------------- | ------------------- |
| Tokens (input / output) | 1954778 / 109463    |
| Hours (human)           | pending measurement |
| Cost (USD)              | 0.1679              |
