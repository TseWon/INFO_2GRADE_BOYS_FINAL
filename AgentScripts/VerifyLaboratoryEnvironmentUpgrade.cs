using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class VerifyLaboratoryEnvironmentUpgrade
{
    public static string Run()
    {
        var sb = new StringBuilder();
        string[] scenes = { "Assets/Scene/SoloScene2.unity", "Assets/Scene/SoloScene3.unity", "Assets/Scene/SoloScene4.unity" };
        foreach (string path in scenes)
        {
            Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            var roots = scene.GetRootGameObjects();
            var upgrade = roots.FirstOrDefault(g => g.name == "Laboratory Environment Upgrade");
            if (upgrade == null)
            {
                sb.AppendLine(path + ": FAIL missing upgrade root");
                continue;
            }

            var all = upgrade.GetComponentsInChildren<Transform>(true);
            int missingScripts = all.Sum(t => GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject));
            int missingMeshes = upgrade.GetComponentsInChildren<MeshFilter>(true).Count(m => m.sharedMesh == null);
            int missingMaterials = upgrade.GetComponentsInChildren<Renderer>(true).Count(r => r.sharedMaterials.Any(m => m == null));
            int enabledLights = upgrade.GetComponentsInChildren<Light>(true).Count(l => l.enabled);
            int cageIntrusions = 0;
            var props = all.FirstOrDefault(t => t.name == "Laboratory Fixtures & Missing Props");
            if (props != null && !path.EndsWith("SoloScene2.unity"))
                cageIntrusions = props.Cast<Transform>().Count(t => t != props && t.position.x >= 98f);

            sb.AppendLine($"{path}: objects={all.Length}, missingScripts={missingScripts}, missingMeshes={missingMeshes}, missingMaterials={missingMaterials}, enabledLights={enabledLights}, cageIntrusions={cageIntrusions}, dirty={scene.isDirty}");
        }
        EditorSceneManager.OpenScene("Assets/Scene/SoloScene2.unity", OpenSceneMode.Single);
        return sb.ToString();
    }
}
