using System;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

public static class CheckProjectNullBindings
{
    public static string Run()
    {
        var output = new StringBuilder();
        const string prefabPath = "Assets/Prefabs/Monsters/ProjectNullMonster_Rigged.prefab";
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        var animator = prefab.GetComponentInChildren<Animator>(true);
        var hierarchy = animator.GetComponentsInChildren<Transform>(true)
            .Select(item => Path(animator.transform, item)).ToHashSet(StringComparer.Ordinal);
        output.AppendLine($"ANIMATOR {Path(prefab.transform, animator.transform)} hierarchy={hierarchy.Count}");
        output.AppendLine("HIERARCHY [" + string.Join(",", hierarchy.Take(18)) + "]");
        string[] files = { "Idle", "Walk", "Run", "Attack", "VentCrawl", "Roar", "Stagger" };
        foreach (string file in files)
        {
            string assetPath = $"Assets/Animations/ProjectNullMonster/FBX/Monster_{file}.fbx";
            var clip = AssetDatabase.LoadAllAssetsAtPath(assetPath).OfType<AnimationClip>()
                .First(item => !item.name.StartsWith("__preview__"));
            var bindings = AnimationUtility.GetCurveBindings(clip);
            int matched = bindings.Count(item => hierarchy.Contains(item.path));
            var distinctPaths = bindings.Select(item => item.path).Distinct().ToArray();
            int matchedPaths = distinctPaths.Count(hierarchy.Contains);
            output.AppendLine($"{file} curves={bindings.Length} matched={matched} paths={distinctPaths.Length} matchedPaths={matchedPaths} sample=[{string.Join(",", distinctPaths.Take(8))}]");
        }
        return output.ToString();
    }

    static string Path(Transform root, Transform item)
    {
        if (item == root) return string.Empty;
        var names = new System.Collections.Generic.Stack<string>();
        for (var current = item; current != null && current != root; current = current.parent) names.Push(current.name);
        return string.Join("/", names);
    }
}
