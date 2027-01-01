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

## Components

| Part | Role |
|---|---|
| `SceneValidator` | Validates one scene text and returns findings `USV001` to `USV004`. |
| `ProjectIndex` | One GUID index from the `.meta` files of `Assets`, `Packages`, `Library/PackageCache` and the packages linked with `file:` in `Packages/manifest.json`; folders that do not exist are listed in `MissingFolders`. |
| `ProjectLayers` | Reads the layer names of `ProjectSettings/TagManager.asset`. |
| `ToolRunner` | The command logic: arguments, limits file, scene discovery, report and exit code. |
| `ToolReport`, `ToolReportJson` | The `tool-report.v1` report and its JSON writer. |
| `cli/Program.cs` | Thin entry point that calls `ToolRunner.Run`. |
| `schemas/c5-tool-report.v1.schema.json` | The C5 schema, a byte copy of the shared contract (SHA-256 `f02112787ac614e62a795cd60e159a6399c6a4866e74eb1d4458455fc00cd3a2`); tests validate every report the runner writes against it with a small checker in `tests/SchemaTests.cs`. |
| `bench/` | Unity editor script and README to save real scenes; not compiled by dotnet. |

## Command

```
unity-scene-validator --project <dir> --limits <file> --json <file> [--scene <file>]...
```

Without `--scene` the command validates every `*.unity` under `Assets`. The readable summary goes to standard output and the JSON report to the `--json` file.

### Limits file

A JSON object that maps each of `USV001`, `USV002`, `USV003` and `USV004` to the maximum number of findings allowed per scene. `config_sha256` is the SHA-256 of this file. A rule missing from the file produces a `no-limit` error finding, and the findings of that rule are reported with a null limit.

### Exit codes

| Code | Meaning |
|---|---|
| 0 | pass |
| 1 | at least one finding with severity `error` |
| 2 | usage or configuration error (no report is written) |
| 3 | no scene found, verdict `not_measured` |

Info findings do not change the verdict. A binary scene becomes a `scene-format` error finding. An unreadable file or scene larger than 64 MiB exits 2. A missing measure is written as `null`.

## Limits enforced

Limits file 1 MiB, scene 64 MiB, `.meta` file 64 KiB (larger ones are not read), one million `.meta` files, 10 000 scenes, 32 layers.

## netstandard2.1

Every API used has an equivalent in `netstandard2.1`: hashing uses `SHA256.Create` with manual hex formatting, and JSON uses the `System.Text.Json` package referenced for that target. No function had to be called as an external command.

## Layer names

`ProjectLayers` parses the `layers:` list of `TagManager.asset` by position. When the file is missing the runner reports an info finding and uses the built-in names of layers 0, 1, 2, 4 and 5.
