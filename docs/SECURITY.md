# Security notes

## Threat model

`Trysac.UnitySceneValidator` parses Unity scene text and, when `MetaIndex.FromDirectory` is called, reads `.cs.meta` files from a directory. It does not start processes, open network connections or deserialize binary object graphs.

Defended:

- Null and empty arguments to public entry points throw `ArgumentNullException` or `ArgumentException` as documented.
- Input that is not a Unity text scene (binary file or missing `%YAML 1.1` header) throws `SceneFormatException` with message `the scene is not in text format; use Force Text`.
- The parser handles only the YAML subset Unity writes for scene files; it is not a general YAML parser.
- `MetaIndex.FromDirectory` throws `DirectoryNotFoundException` when the directory does not exist.
- No `BinaryFormatter`, shell execution or network access is used.

Not defended:

- The library does not run the Unity editor, expand prefabs, repair scenes or validate binary scene serialization.
- GUID checks only compare against the set supplied in `SceneValidatorOptions.KnownScriptGuids`; they do not verify that the script file exists on disk.
- Layer checks rely on `SceneValidatorOptions.LayerNames`; without a mapping, layer names are not checked.
- It does not sandbox or limit the size of files passed as strings or scanned by `MetaIndex.FromDirectory`.

## Publishing

Releases are git tags; publishing to nuget.org needs an account and an API key, which are never stored in the repository.

To report a vulnerability, see [SECURITY.md](../SECURITY.md).
