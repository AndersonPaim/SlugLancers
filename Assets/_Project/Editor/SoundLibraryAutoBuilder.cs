// Put this file in an folder named "Editor", e.g. Assets/_Project/Scripts/Editor/
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// Keeps Assets/Resources/SoundLibrary.asset in sync with every SoundEffectData
/// inside SfxFolder. The library asset is created automatically if it doesn't exist.
/// Rebuilds when SFX assets are added/removed/moved, when entering Play Mode,
/// and before a build.
/// </summary>
public class SoundLibraryAutoBuilder : AssetPostprocessor, IPreprocessBuildWithReport
{
    private const string SfxFolder = "Assets/_Project/Data/Audio/SFXs";
    private const string ResourcesFolder = "Assets/Resources";
    private const string LibraryPath = "Assets/Resources/SoundLibrary.asset";

    public int callbackOrder => 0;

    public void OnPreprocessBuild(BuildReport report)
    {
        Rebuild();
    }

    [InitializeOnLoadMethod]
    private static void HookPlayMode()
    {
        EditorApplication.playModeStateChanged += state =>
        {
            if (state == PlayModeStateChange.ExitingEditMode) Rebuild();
        };
    }

    private static void OnPostprocessAllAssets(
        string[] imported, string[] deleted, string[] moved, string[] movedFrom)
    {
        if (TouchesSfxFolder(imported) || TouchesSfxFolder(deleted) ||
            TouchesSfxFolder(moved) || TouchesSfxFolder(movedFrom))
        {
            EditorApplication.delayCall += Rebuild;
        }
    }

    private static bool TouchesSfxFolder(string[] paths)
    {
        foreach (var path in paths)
        {
            if (path.StartsWith(SfxFolder)) return true;
        }
        return false;
    }

    [MenuItem("Tools/Audio/Rebuild Sound Library")]
    public static void Rebuild()
    {
        if (!AssetDatabase.IsValidFolder(SfxFolder))
        {
            Debug.LogWarning($"[SoundLibraryAutoBuilder] Folder not found: {SfxFolder}");
            return;
        }

        var library = AssetDatabase.LoadAssetAtPath<SoundLibrary>(LibraryPath);
        if (library == null)
        {
            if (!AssetDatabase.IsValidFolder(ResourcesFolder))
                AssetDatabase.CreateFolder("Assets", "Resources");

            library = ScriptableObject.CreateInstance<SoundLibrary>();
            AssetDatabase.CreateAsset(library, LibraryPath);
        }

        var found = AssetDatabase.FindAssets("t:SoundEffectData", new[] { SfxFolder })
            .Select(AssetDatabase.GUIDToAssetPath)
            .OrderBy(path => path)
            .Select(AssetDatabase.LoadAssetAtPath<SoundEffectData>)
            .Where(data => data != null)
            .ToList();

        var serialized = new SerializedObject(library);
        var list = serialized.FindProperty("effects");

        // Skip the write if nothing changed, so we don't dirty the asset needlessly.
        var current = new List<Object>();
        for (int i = 0; i < list.arraySize; i++)
            current.Add(list.GetArrayElementAtIndex(i).objectReferenceValue);

        if (current.SequenceEqual(found)) return;

        list.arraySize = found.Count;
        for (int i = 0; i < found.Count; i++)
            list.GetArrayElementAtIndex(i).objectReferenceValue = found[i];

        serialized.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(library);
        AssetDatabase.SaveAssets();
    }
}