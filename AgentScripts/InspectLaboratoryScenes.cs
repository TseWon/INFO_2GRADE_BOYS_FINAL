using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class InspectLaboratoryScenes
{
    public static string Run()
    {
        var current = SceneManager.GetActiveScene();
        if (current.isDirty)
            return "REFUSED: active scene has unsaved changes: " + current.path;

        string restorePath = current.path;
        var sb = new StringBuilder();
        string[] paths =
        {
            "Assets/Scene/SoloScene2.unity",
            "Assets/Scene/SoloScene3.unity",
            "Assets/Scene/SoloScene4.unity"
        };

        try
        {
            foreach (string path in paths)
            {
                var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                var roots = scene.GetRootGameObjects();
                var all = roots.SelectMany(r => r.GetComponentsInChildren<Transform>(true)).ToArray();
                var renderers = roots.SelectMany(r => r.GetComponentsInChildren<Renderer>(true)).ToArray();
                var lights = roots.SelectMany(r => r.GetComponentsInChildren<Light>(true)).ToArray();
                var colliders = roots.SelectMany(r => r.GetComponentsInChildren<Collider>(true)).ToArray();

                sb.AppendLine("=== " + path + " ===");
                sb.AppendLine($"roots={roots.Length}, objects={all.Length}, renderers={renderers.Length}, lights={lights.Length}, colliders={colliders.Length}");
                sb.AppendLine("ROOTS: " + string.Join(" | ", roots.Select(r => r.name)));

                foreach (var r in renderers
                    .Where(r => r != null && r.bounds.size.sqrMagnitude > 0.01f)
                    .OrderByDescending(r => r.bounds.size.x * r.bounds.size.y * r.bounds.size.z)
                    .Take(18))
                {
                    Bounds b = r.bounds;
                    sb.AppendLine($"R {PathOf(r.transform)} :: center=({b.center.x:F1},{b.center.y:F1},{b.center.z:F1}) size=({b.size.x:F1},{b.size.y:F1},{b.size.z:F1})");
                }

                var labRoots = all.Where(t =>
                    t.name.IndexOf("Lab", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    t.name.IndexOf("Research", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    t.name.IndexOf("Experiment", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    t.name.IndexOf("Prop", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    t.name.IndexOf("LED", StringComparison.OrdinalIgnoreCase) >= 0)
                    .Take(80)
                    .Select(t => PathOf(t));
                sb.AppendLine("LAB: " + string.Join(" | ", labRoots));
            }
        }
        finally
        {
            if (!string.IsNullOrEmpty(restorePath))
                EditorSceneManager.OpenScene(restorePath, OpenSceneMode.Single);
        }

        return sb.ToString();
    }

    private static string PathOf(Transform t)
    {
        var names = new Stack<string>();
        while (t != null)
        {
            names.Push(t.name);
            t = t.parent;
        }
        return string.Join("/", names);
    }
}
