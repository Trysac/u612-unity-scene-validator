# Changelog

All notable changes to this project are documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and this project
adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

### Added

- Add the results of the engine run of 2027-01-01 in `evidence/`, and state the tested level and engine in the README.
- Add a project-wide GUID index (Assets, Packages, Library/PackageCache and the packages linked with `file:`), the `unity-scene-validator` command writing a `tool-report.v1` JSON with exit codes 0-3, the C5 schema, text fixtures and the Unity 6000.3 `bench/MakeScenes.cs` script. Findings within a limit are reported as `info`, and a scene outside the project is named by its file name only.
- Added `SceneValidator` for Unity text scenes: detects missing scripts, unknown script GUIDs, unnamed layers, and Rigidbody without colliders. Includes `TagManagerReader`, `MetaIndex`, custom rule support, and `SceneFormatException` for non-text input.
- The library targets netstandard2.1 as well as net10.0, so a Unity project can reference it.
- Add the `cli/` console project that builds the `unity-scene-validator` executable.
- Initial project structure from the factory utility template.

### Changed

- `MetaIndex.Guids` and `SceneValidatorOptions.KnownScriptGuids` are now `ISet<string>`; `IReadOnlySet<string>` does not exist in netstandard2.1.

### Fixed

- Write the command line output as UTF-8 on Windows when it is redirected to a file.
