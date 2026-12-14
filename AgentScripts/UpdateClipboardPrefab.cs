using UnityEditor;
using UnityEngine;

public static class UpdateClipboardPrefab
{
    public static string Run()
    {
        const string path = "Assets/Prefabs/Characters/ResearchClipboard.prefab";
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            Set(root.transform, "Board", Vector3.zero, new Vector3(0.38f, 0.022f, 0.52f));
            Set(root.transform, "Paper", new Vector3(0f, -0.015f, 0.012f), new Vector3(0.33f, 0.006f, 0.44f));
            Set(root.transform, "Metal Clip", new Vector3(0f, -0.028f, 0.215f), new Vector3(0.12f, 0.016f, 0.055f));
            Set(root.transform, "Left Grip", new Vector3(-0.16f, 0f, -0.12f), Vector3.one);
            Set(root.transform, "Right Grip", new Vector3(0.16f, 0f, -0.12f), Vector3.one);
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
        AssetDatabase.SaveAssets();
        return "CLIPBOARD_PREFAB_UPDATED";
    }

    static void Set(Transform root, string name, Vector3 position, Vector3 scale)
    {
        var item = root.Find(name);
        if (item == null) throw new System.InvalidOperationException($"Missing clipboard child: {name}");
        item.localPosition = position;
        item.localScale = scale;
    }
}
