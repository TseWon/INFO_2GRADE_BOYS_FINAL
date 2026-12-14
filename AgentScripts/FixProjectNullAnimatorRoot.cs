using System.Linq;
using UnityEditor;
using UnityEngine;

public static class FixProjectNullAnimatorRoot
{
    public static string Run()
    {
        const string prefabPath = "Assets/Prefabs/Monsters/ProjectNullMonster_Rigged.prefab";
        const string controllerPath = "Assets/Animations/ProjectNullMonster/ProjectNullMonster.controller";
        var controller = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(controllerPath);
        var root = PrefabUtility.LoadPrefabContents(prefabPath);
        try
        {
            var rig = root.GetComponentsInChildren<Transform>(true)
                .FirstOrDefault(item => item.name == "ProjectNullMonster_Rig");
            if (rig == null) throw new System.InvalidOperationException("ProjectNullMonster_Rig transform not found");
            var correctAnimator = rig.GetComponent<Animator>();
            foreach (var oldAnimator in root.GetComponentsInChildren<Animator>(true)
                         .Where(item => item != correctAnimator).ToArray())
                Object.DestroyImmediate(oldAnimator);
            if (correctAnimator == null) correctAnimator = rig.gameObject.AddComponent<Animator>();
            correctAnimator.runtimeAnimatorController = controller;
            correctAnimator.applyRootMotion = false;
            correctAnimator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            correctAnimator.updateMode = AnimatorUpdateMode.Normal;
            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
        AssetDatabase.SaveAssets();
        return "PROJECT_NULL_ANIMATOR_MOVED_TO_RIG_ROOT";
    }
}
