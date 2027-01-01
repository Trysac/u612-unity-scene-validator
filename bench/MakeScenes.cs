#if UNITY_EDITOR
// Editor script for Unity 6000.3. Copy it to Assets/Editor/, copy BenchMarker.cs and BenchDeleted.cs
// to Assets/Bench/, then run the menu item Tools > Scene Validator > Make Scenes.
// It is not compiled by dotnet and has not been run by the factory that wrote it.
using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class MakeScenes
{
    private const string OutputFolder = "Assets/Scenes/Bench";
    private const string MarkerScript = "Assets/Bench/BenchMarker.cs";
    private const string DeletedScript = "Assets/Bench/BenchDeleted.cs";

    [MenuItem("Tools/Scene Validator/Make Scenes")]
    public static void Make()
    {
        Type marker = Load(MarkerScript);
        Type deleted = Load(DeletedScript);
        Directory.CreateDirectory(OutputFolder);

        // Correct scene: layer 0, Rigidbody with a collider, a script that stays in the project.
        Save("correct", go =>
        {
            go.AddComponent<Rigidbody>();
            go.AddComponent<BoxCollider>();
            go.AddComponent(marker);
        });

        // USV001: the script reference of the component is set to null, which serializes as fileID 0.
        Save("usv001-missing-script", go =>
        {
            Component component = go.AddComponent(marker);
            var serialized = new SerializedObject(component);
            serialized.FindProperty("m_Script").objectReferenceValue = null;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        });

        // USV002: the scene stores the GUID of BenchDeleted.cs; the script is deleted at the end of this method.
        Save("usv002-unknown-guid", go => go.AddComponent(deleted));

        // USV003: layer 9 has no name in a new project.
        Save("usv003-unnamed-layer", go => go.layer = 9);

        // USV004: a Rigidbody and no collider on the object or its children.
        Save("usv004-rigidbody-no-collider", go => go.AddComponent<Rigidbody>());

        AssetDatabase.DeleteAsset(DeletedScript);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
    }

    private static Type Load(string path)
    {
        var script = AssetDatabase.LoadAssetAtPath<MonoScript>(path);
        Type type = script != null ? script.GetClass() : null;
        if (type == null)
        {
            throw new InvalidOperationException("Script not found or not compiled: " + path);
        }

        return type;
    }

    private static void Save(string name, Action<GameObject> configure)
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var subject = new GameObject("Subject");
        configure(subject);
        if (!EditorSceneManager.SaveScene(scene, OutputFolder + "/" + name + ".unity"))
        {
            throw new InvalidOperationException("Could not save scene " + name);
        }
    }
}
#endif
