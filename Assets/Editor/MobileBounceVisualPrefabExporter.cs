#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

public static class MobileBounceVisualPrefabExporter
{
    [MenuItem("Tools/Breakout/导出素材库预制体")]
    public static void ExportVisualLibraryPrefabs()
    {
        MobileBounceVisualLibrary library = Object.FindFirstObjectByType<MobileBounceVisualLibrary>();
        if (library == null)
        {
            Debug.LogWarning("没有找到 Visual Asset Library。");
            return;
        }

        EnsureFolder("Assets/Prefabs");
        EnsureFolder("Assets/Prefabs/VisualLibrary");

        for (int i = 0; i < library.transform.childCount; i++)
        {
            Transform source = library.transform.GetChild(i);
            GameObject copy = Object.Instantiate(source.gameObject);
            copy.name = source.name;
            string path = "Assets/Prefabs/VisualLibrary/" + source.name + ".prefab";
            PrefabUtility.SaveAsPrefabAsset(copy, path);
            Object.DestroyImmediate(copy);
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("已导出 Visual Asset Library 的全部素材预制体。");
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path))
            return;

        string parent = path.Substring(0, path.LastIndexOf('/'));
        string folderName = path.Substring(path.LastIndexOf('/') + 1);
        AssetDatabase.CreateFolder(parent, folderName);
    }
}
#endif
