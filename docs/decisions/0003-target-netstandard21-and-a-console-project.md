# 3. Target netstandard2.1 and add a console project

- Status: accepted
- Date: 2027-01-01

## Context

The library is for Unity projects, but it only targeted net10.0, which the Unity 6 editor cannot load. The command had no executable project of its own.

## Decision

- `src/Library.csproj` targets `netstandard2.1` and `net10.0`.
- `cli/Cli.csproj` builds the `unity-scene-validator` executable on net10.0. It is not packable.
- `MetaIndex.Guids` and `SceneValidatorOptions.KnownScriptGuids` are `ISet<string>` instead of `IReadOnlySet<string>`, which netstandard2.1 does not have.

## Consequences

- Both targets compile on every build. The tests run on net10.0 only.
- `System.Text.Json` is a package dependency on netstandard2.1 and part of the framework on net10.0.
