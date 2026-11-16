using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class VerifyLaboratoryPropExpansion
{
    public static string Run()
    {
        var sb = new StringBuilder();
        string[] paths = { "Assets/Scene/SoloScene2.unity", "Assets/Scene/SoloScene3.unity", "Assets/Scene/SoloScene4.unity" };
        foreach (string path in paths)
        {
            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            var root = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "Laboratory Prop Expansion");
            if (root == null) { sb.AppendLine(path + ": FAIL missing root"); continue; }
            var trs = root.GetComponentsInChildren<Transform>(true);
            int missingScripts = trs.Sum(t => GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject));
            int missingMeshes = root.GetComponentsInChildren<MeshFilter>(true).Count(x => x.sharedMesh == null);
            int missingMaterials = root.GetComponentsInChildren<Renderer>(true).Count(x => x.sharedMaterials.Any(m => m == null));
            int colliders = root.GetComponentsInChildren<Collider>(true).Length;
            int cageIntrusions = path.EndsWith("SoloScene2.unity") ? 0 : root.transform.Cast<Transform>().Count(t => t.position.x >= 98f);
            sb.AppendLine($"{path}: instances={root.transform.childCount}, objects={trs.Length}, missingScripts={missingScripts}, missingMeshes={missingMeshes}, missingMaterials={missingMaterials}, colliders={colliders}, cageIntrusions={cageIntrusions}, dirty={scene.isDirty}");
        }
        EditorSceneManager.OpenScene("Assets/Scene/SoloScene2.unity", OpenSceneMode.Single);
        return sb.ToString();
    }
}
