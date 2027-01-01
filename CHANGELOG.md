# Changelog

All notable changes to this project are documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and this project
adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

### Added

- Added `SceneValidator` for Unity text scenes: detects missing scripts, unknown script GUIDs, unnamed layers, and Rigidbody without colliders. Includes `TagManagerReader`, `MetaIndex`, custom rule support, and `SceneFormatException` for non-text input.
- The library targets netstandard2.1 as well as net10.0, so a Unity project can reference it.
- Add the `cli/` console project that builds the `unity-scene-validator` executable.
- Initial project structure from the factory utility template.

### Changed

- `MetaIndex.Guids` and `SceneValidatorOptions.KnownScriptGuids` are now `ISet<string>`; `IReadOnlySet<string>` does not exist in netstandard2.1.
