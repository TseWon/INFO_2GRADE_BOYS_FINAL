using System;
using System.Linq;
using HollowCreek;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class ProjectNullMonsterSceneInstaller
{
    const string ModelPath = "Assets/Meshy/ProjectNullMonsterRig/Final/ProjectNullMonster_Rigged.fbx";
    const string PrefabPath = "Assets/Prefabs/Monsters/ProjectNullMonster_Rigged.prefab";
    const string ControllerPath = "Assets/Animations/ProjectNullMonster/ProjectNullMonster.controller";
    const string VisualName = "ProjectNullMonster_Rigged_Visual";

    static readonly (string state, string path, bool loop)[] AnimationAssets =
    {
        ("Idle", "Assets/Animations/ProjectNullMonster/FBX/Monster_Idle.fbx", true),
        ("Walk", "Assets/Animations/ProjectNullMonster/FBX/Monster_Walk.fbx", true),
        ("Run", "Assets/Animations/ProjectNullMonster/FBX/Monster_Run.fbx", true),
        ("Attack", "Assets/Animations/ProjectNullMonster/FBX/Monster_Attack.fbx", false),
        ("VentCrawl", "Assets/Animations/ProjectNullMonster/FBX/Monster_VentCrawl.fbx", true),
        ("Roar", "Assets/Animations/ProjectNullMonster/FBX/Monster_Roar.fbx", false),
        ("Stagger", "Assets/Animations/ProjectNullMonster/FBX/Monster_Stagger.fbx", false),
    };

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
        ConfigureAnimationAssets();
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

    static void ConfigureAnimationAssets()
    {
        AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);
        var clips = new System.Collections.Generic.Dictionary<string, AnimationClip>();
        foreach (var entry in AnimationAssets)
        {
            var importer = AssetImporter.GetAtPath(entry.path) as ModelImporter;
            if (importer == null)
                throw new InvalidOperationException($"Monster animation importer not found: {entry.path}");
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.avatarSetup = ModelImporterAvatarSetup.NoAvatar;
            importer.importAnimation = true;
            var importedClips = importer.defaultClipAnimations;
            for (int i = 0; i < importedClips.Length; i++)
            {
                importedClips[i].name = entry.state;
                importedClips[i].loopTime = entry.loop;
                importedClips[i].loopPose = entry.loop;
                importedClips[i].keepOriginalOrientation = true;
                importedClips[i].keepOriginalPositionY = true;
                importedClips[i].keepOriginalPositionXZ = true;
            }
            importer.clipAnimations = importedClips;
            importer.SaveAndReimport();
            var clip = AssetDatabase.LoadAllAssetsAtPath(entry.path)
                .OfType<AnimationClip>()
                .FirstOrDefault(item => !item.name.StartsWith("__preview__", StringComparison.OrdinalIgnoreCase));
            if (clip == null)
                throw new InvalidOperationException($"No animation clip imported from {entry.path}");
            clips[entry.state] = clip;
        }

        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath)
                         ?? AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
        BuildController(controller, clips);

        var prefab = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            var rigRoot = prefab.GetComponentsInChildren<Transform>(true)
                .FirstOrDefault(item => item.name == "ProjectNullMonster_Rig");
            if (rigRoot == null) throw new InvalidOperationException("PROJECT NULL rig root was not found in the prefab.");
            var animator = rigRoot.GetComponent<Animator>();
            foreach (var misplaced in prefab.GetComponentsInChildren<Animator>(true).Where(item => item != animator).ToArray())
                UnityEngine.Object.DestroyImmediate(misplaced);
            if (animator == null) animator = rigRoot.gameObject.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            if (prefab.GetComponent<ProjectNullAnimationDriver>() == null)
                prefab.AddComponent<ProjectNullAnimationDriver>();
            if (prefab.GetComponent<ProjectNullVentPursuitFX>() == null)
                prefab.AddComponent<ProjectNullVentPursuitFX>();
            PrefabUtility.SaveAsPrefabAsset(prefab, PrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(prefab);
        }
        AssetDatabase.SaveAssets();
    }

    static void BuildController(AnimatorController controller, System.Collections.Generic.IReadOnlyDictionary<string, AnimationClip> clips)
    {
        controller.parameters = Array.Empty<AnimatorControllerParameter>();
        controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
        controller.AddParameter("IsVent", AnimatorControllerParameterType.Bool);
        controller.AddParameter("Attack", AnimatorControllerParameterType.Trigger);
        controller.AddParameter("Roar", AnimatorControllerParameterType.Trigger);
        controller.AddParameter("Stagger", AnimatorControllerParameterType.Trigger);

        var machine = controller.layers[0].stateMachine;
        foreach (var child in machine.states.ToArray()) machine.RemoveState(child.state);
        foreach (var child in machine.stateMachines.ToArray()) machine.RemoveStateMachine(child.stateMachine);
        foreach (var transition in machine.anyStateTransitions.ToArray()) machine.RemoveAnyStateTransition(transition);

        var idle = AddState(machine, "Idle", clips["Idle"]);
        var walk = AddState(machine, "Walk", clips["Walk"]);
        var run = AddState(machine, "Run", clips["Run"]);
        var vent = AddState(machine, "VentCrawl", clips["VentCrawl"]);
        var attack = AddState(machine, "Attack", clips["Attack"]);
        var roar = AddState(machine, "Roar", clips["Roar"]);
        var stagger = AddState(machine, "Stagger", clips["Stagger"]);
        machine.defaultState = idle;

        AddCondition(idle, walk, AnimatorConditionMode.Greater, 0.08f, "Speed", 0.18f);
        AddCondition(walk, idle, AnimatorConditionMode.Less, 0.08f, "Speed", 0.18f);
        AddCondition(walk, run, AnimatorConditionMode.Greater, 2.6f, "Speed", 0.14f);
        AddCondition(run, walk, AnimatorConditionMode.Less, 2.6f, "Speed", 0.16f);

        var toVent = machine.AddAnyStateTransition(vent);
        ConfigureTransition(toVent, 0.12f);
        toVent.AddCondition(AnimatorConditionMode.If, 0f, "IsVent");
        var fromVent = vent.AddTransition(run);
        ConfigureTransition(fromVent, 0.16f);
        fromVent.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsVent");

        AddTrigger(machine, attack, "Attack", 0.06f);
        AddTrigger(machine, roar, "Roar", 0.08f);
        AddTrigger(machine, stagger, "Stagger", 0.06f);
        AddExit(attack, idle, 0.88f, 0.12f);
        AddExit(roar, idle, 0.9f, 0.16f);
        AddExit(stagger, idle, 0.88f, 0.12f);
        EditorUtility.SetDirty(controller);
    }

    static AnimatorState AddState(AnimatorStateMachine machine, string name, Motion motion)
    {
        var state = machine.AddState(name);
        state.motion = motion;
        state.writeDefaultValues = true;
        return state;
    }

    static void AddCondition(AnimatorState from, AnimatorState to, AnimatorConditionMode mode, float threshold, string parameter, float duration)
    {
        var transition = from.AddTransition(to);
        ConfigureTransition(transition, duration);
        transition.AddCondition(mode, threshold, parameter);
    }

    static void AddTrigger(AnimatorStateMachine machine, AnimatorState state, string parameter, float duration)
    {
        var transition = machine.AddAnyStateTransition(state);
        ConfigureTransition(transition, duration);
        transition.AddCondition(AnimatorConditionMode.If, 0f, parameter);
    }

    static void AddExit(AnimatorState from, AnimatorState to, float exitTime, float duration)
    {
        var transition = from.AddTransition(to);
        transition.hasExitTime = true;
        transition.exitTime = exitTime;
        transition.duration = duration;
    }

    static void ConfigureTransition(AnimatorStateTransition transition, float duration)
    {
        transition.hasExitTime = false;
        transition.hasFixedDuration = true;
        transition.duration = duration;
        transition.canTransitionToSelf = false;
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

            visual = instance.transform;
            changed = true;
        }

        var visualAnimator = visual.GetComponentInChildren<Animator>(true);
        var controller = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(ControllerPath);
        if (visualAnimator != null && visualAnimator.runtimeAnimatorController != controller)
        {
            visualAnimator.runtimeAnimatorController = controller;
            visualAnimator.applyRootMotion = false;
            visualAnimator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            changed = true;
        }
        if (visual.GetComponent<ProjectNullAnimationDriver>() == null)
        {
            visual.gameObject.AddComponent<ProjectNullAnimationDriver>();
            changed = true;
        }
        if (visual.GetComponent<ProjectNullVentPursuitFX>() == null)
        {
            visual.gameObject.AddComponent<ProjectNullVentPursuitFX>();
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
