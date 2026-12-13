using System;
using System.Linq;
using HollowCreek;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class ProjectNullMonsterSceneInstaller
{
    const string ModelPath = "Assets/Meshy/ProjectNullMonsterRig/Final/ProjectNullMonster_Rigged.fbx";
    const string PrefabPath = "Assets/Prefabs/Monsters/ProjectNullMonster_Rigged.prefab";
    const string VisualName = "ProjectNullMonster_Rigged_Visual";

    static readonly string[] ScenePaths =
    {
        "Assets/Scene/SoloScene1.unity",
        "Assets/Scene/SoloScene3.unity",
        "Assets/Scene/SoloScene4.unity",
        "Assets/Scene/SoloScene5.unity"
    };

    [MenuItem("Tools/Hollow Creek/Install Project Null Monster Visuals")]
    public static void Install()
    {
        ConfigureIdleLoop();

        var monsterPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        if (monsterPrefab == null)
            throw new InvalidOperationException($"Monster prefab not found: {PrefabPath}");

        string previouslyOpenScene = SceneManager.GetActiveScene().path;
        try
        {
            foreach (string scenePath in ScenePaths)
                InstallInScene(scenePath, monsterPrefab);
        }
        finally
        {
            if (!string.IsNullOrEmpty(previouslyOpenScene))
                EditorSceneManager.OpenScene(previouslyOpenScene, OpenSceneMode.Single);
        }

        AssetDatabase.SaveAssets();
        Debug.Log("PROJECT NULL rigged visuals installed in SoloScene1, 3, 4, and 5.");
    }

    static void ConfigureIdleLoop()
    {
        var importer = AssetImporter.GetAtPath(ModelPath) as ModelImporter;
        if (importer == null)
            throw new InvalidOperationException($"Monster model importer not found: {ModelPath}");

        var clips = importer.defaultClipAnimations;
        bool changed = false;
        for (int i = 0; i < clips.Length; i++)
        {
            if (clips[i].name.IndexOf("Idle", StringComparison.OrdinalIgnoreCase) < 0 || clips[i].loopTime)
                continue;

            clips[i].loopTime = true;
            changed = true;
        }

        if (!changed)
            return;

        importer.clipAnimations = clips;
        importer.SaveAndReimport();
    }

    static void InstallInScene(string scenePath, GameObject monsterPrefab)
    {
        Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        var campaign = scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<HollowCreekCampaign>(true))
            .FirstOrDefault();

        if (campaign == null || campaign.monster == null)
            throw new InvalidOperationException($"Campaign monster anchor is missing in {scenePath}");

        Transform anchor = campaign.monster;
        Transform visual = anchor.Find(VisualName);
        bool changed = false;

        if (visual == null)
        {
            foreach (var renderer in anchor.GetComponentsInChildren<Renderer>(true))
            {
                renderer.enabled = false;
                EditorUtility.SetDirty(renderer);
            }

            var instance = PrefabUtility.InstantiatePrefab(monsterPrefab, scene) as GameObject;
            if (instance == null)
                throw new InvalidOperationException($"Could not instantiate monster prefab in {scenePath}");

            instance.name = VisualName;
            instance.transform.SetParent(anchor, false);
            instance.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            instance.transform.localScale = Vector3.one;

            foreach (var collider in instance.GetComponentsInChildren<Collider>(true))
                collider.enabled = false;

            var animator = instance.GetComponentInChildren<Animator>(true);
            if (animator != null)
            {
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            }

            changed = true;
        }

        if (changed)
        {
            EditorUtility.SetDirty(anchor);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
    }
}
