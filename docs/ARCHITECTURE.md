# Architecture

## Overview

The library parses Unity scene files in text YAML format and builds an internal graph of GameObjects, Transforms and Components. Validation rules then traverse this graph to produce findings.

## Key Components

- `SceneValidator`: public entry point that orchestrates parsing, rule execution and report creation.
- `SceneParser` (internal): parses the YAML subset Unity writes into documents.
- `SceneGraph` (internal): builds the object graph from parsed documents, resolving references by file ID.
- `YamlNode`, `YamlScalar`, `YamlSequence`, `YamlMapping` (internal): YAML node types used by the parser.
- Built-in rules: `USV001` (missing script), `USV002` (unknown script GUID), `USV003` (unnamed layer), `USV004` (`Rigidbody` without collider).
- `ISceneRule`: custom rule contract for project-specific checks.
- `TagManagerReader`: reads layer names from `ProjectSettings/TagManager.asset` text.
- `MetaIndex`: indexes script GUIDs from `.cs.meta` files.

## Design Decisions

- The parser is intentionally limited to the YAML constructs Unity writes for scenes; it is not a general YAML parser.
- Findings are produced in file order.
- Stripped prefab documents are skipped and counted in `SceneReport.SkippedPrefabObjects`.
- The public API exposes read-only report data and does not reference `UnityEngine`.

## Error Handling

- `SceneFormatException` indicates the input is not a Unity text scene (binary or missing `%YAML 1.1`).
- Invalid input to public methods throws `ArgumentException` or `ArgumentNullException` as documented.
- `MetaIndex.FromDirectory` throws `DirectoryNotFoundException` when the directory does not exist.
