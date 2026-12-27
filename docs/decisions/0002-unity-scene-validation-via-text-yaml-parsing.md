# Unity scene validation via text YAML parsing

Status: accepted (generated, pending human review)

## Context

Broken references in Unity scenes appear only when someone opens the editor. CI needs a way to validate scenes without the editor.

## Decision

Parse the text YAML format that Unity writes when Force Text is enabled. Build a graph of GameObjects, Transforms, and Components, then apply validation rules.

## Consequences

The library works purely on text files, enabling CI integration. It does not support binary scenes, prefab expansion, or repairs. The YAML parser is limited to the subset Unity actually writes.
