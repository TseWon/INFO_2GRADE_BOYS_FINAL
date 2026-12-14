using System;
using System.Collections.Generic;
using System.Linq;
using HollowCreek;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class CompanionSoldierAnimationInstaller
{
    const string ControllerPath = "Assets/Animations/Soldiers/CompanionSoldiers.controller";
    const string ClipboardPath = "Assets/Prefabs/Characters/ResearchClipboard.prefab";
    const string MaterialFolder = "Assets/Materials/Characters";
    const string PrefabFolder = "Assets/Prefabs/Characters";

    static readonly (string state, string path, bool loop)[] CustomAnimations =
    {
        ("Idle", "Assets/Animations/Soldiers/FBX/Soldier_Idle.fbx", true),
        ("DocumentIdle", "Assets/Animations/Soldiers/FBX/Soldier_DocumentIdle.fbx", true),
        ("DocumentInspect", "Assets/Animations/Soldiers/FBX/Soldier_DocumentInspect.fbx", false),
        ("LookAround", "Assets/Animations/Soldiers/FBX/Soldier_LookAround.fbx", false),
    };

    static readonly string[] ScenePaths =
    {
        "Assets/Scene/SoloScene1.unity", "Assets/Scene/SoloScene2.unity", "Assets/Scene/SoloScene3.unity",
        "Assets/Scene/SoloScene4.unity", "Assets/Scene/SoloScene5.unity"
    };

    [MenuItem("Tools/Companion Soldiers/Install Animation System")]
    public static void Install()
    {
        AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);
        var clips = ConfigureClips();
        var controller = BuildController(clips);
        var clipboard = BuildClipboardPrefab();
        var setup = EditorSceneManager.GetSceneManagerSetup();
        try
        {
            foreach (var path in ScenePaths) InstallScene(path, controller, clipboard);
        }
        finally
        {
            if (setup.Length > 0) EditorSceneManager.RestoreSceneManagerSetup(setup);
        }
        AssetDatabase.SaveAssets();
        Debug.Log("Companion soldier animation system installed in SoloScene1-5.");
    }

    static Dictionary<string, AnimationClip> ConfigureClips()
    {
        var result = new Dictionary<string, AnimationClip>();
        foreach (var entry in CustomAnimations)
        {
            ConfigureHumanoid(entry.path, entry.state, entry.loop);
            result[entry.state] = LoadClip(entry.path);
        }
        const string walkPath = "Assets/Characters/Companions/TacticalSoldier/TacticalSoldier_Walk.fbx";
        const string runPath = "Assets/Characters/Companions/TacticalSoldier/TacticalSoldier_Run.fbx";
        ConfigureHumanoid(walkPath, "Walk", true);
        ConfigureHumanoid(runPath, "Run", true);
        result["Walk"] = LoadClip(walkPath);
        result["Run"] = LoadClip(runPath);
        return result;
    }

    static void ConfigureHumanoid(string path, string clipName, bool loop)
    {
        var importer = AssetImporter.GetAtPath(path) as ModelImporter;
        if (importer == null) throw new InvalidOperationException($"Animation importer not found: {path}");
        importer.animationType = ModelImporterAnimationType.Human;
        importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        importer.importAnimation = true;
        var clips = importer.defaultClipAnimations;
        for (int i = 0; i < clips.Length; i++)
        {
            clips[i].name = clipName;
            clips[i].loopTime = loop;
            clips[i].loopPose = loop;
            clips[i].keepOriginalOrientation = true;
            clips[i].keepOriginalPositionY = true;
            clips[i].keepOriginalPositionXZ = true;
        }
        importer.clipAnimations = clips;
        importer.SaveAndReimport();
    }

    static AnimationClip LoadClip(string path)
    {
        return AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>()
            .First(clip => !clip.name.StartsWith("__preview__", StringComparison.OrdinalIgnoreCase));
    }

    static AnimatorController BuildController(IReadOnlyDictionary<string, AnimationClip> clips)
    {
        EnsureFolder("Assets/Animations", "Soldiers");
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath)
                         ?? AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
        controller.parameters = Array.Empty<AnimatorControllerParameter>();
        controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
        controller.AddParameter("IsRunning", AnimatorControllerParameterType.Bool);
        controller.AddParameter("IsHoldingDocument", AnimatorControllerParameterType.Bool);
        controller.AddParameter("IsInspecting", AnimatorControllerParameterType.Bool);
        controller.AddParameter("IsLookingAround", AnimatorControllerParameterType.Bool);
        var layer = controller.layers[0];
        layer.iKPass = true;
        controller.layers = new[] { layer };
        var machine = layer.stateMachine;
        foreach (var child in machine.states.ToArray()) machine.RemoveState(child.state);
        foreach (var transition in machine.anyStateTransitions.ToArray()) machine.RemoveAnyStateTransition(transition);

        var idle = State(machine, "Idle", clips["Idle"]);
        var walk = State(machine, "Walk", clips["Walk"]);
        var run = State(machine, "Run", clips["Run"]);
        var document = State(machine, "DocumentIdle", clips["DocumentIdle"]);
        var inspect = State(machine, "DocumentInspect", clips["DocumentInspect"]);
        var look = State(machine, "LookAround", clips["LookAround"]);
        machine.defaultState = idle;
        Condition(idle, walk, AnimatorConditionMode.Greater, 0.08f, "Speed", 0.18f);
        Condition(walk, idle, AnimatorConditionMode.Less, 0.08f, "Speed", 0.18f);
        Condition(walk, run, AnimatorConditionMode.If, 0f, "IsRunning", 0.12f);
        Condition(run, walk, AnimatorConditionMode.IfNot, 0f, "IsRunning", 0.15f);
        var holdTransition = Any(machine, document, AnimatorConditionMode.If, "IsHoldingDocument", 0.2f);
        holdTransition.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsInspecting");
        Condition(document, idle, AnimatorConditionMode.IfNot, 0f, "IsHoldingDocument", 0.2f);
        Condition(document, inspect, AnimatorConditionMode.If, 0f, "IsInspecting", 0.15f);
        Condition(inspect, document, AnimatorConditionMode.IfNot, 0f, "IsInspecting", 0.15f);
        Any(machine, look, AnimatorConditionMode.If, "IsLookingAround", 0.2f);
        Condition(look, idle, AnimatorConditionMode.IfNot, 0f, "IsLookingAround", 0.2f);
        EditorUtility.SetDirty(controller);
        return controller;
    }

    static AnimatorState State(AnimatorStateMachine machine, string name, Motion motion)
    {
        var state = machine.AddState(name);
        state.motion = motion;
        return state;
    }

    static void Condition(AnimatorState from, AnimatorState to, AnimatorConditionMode mode, float threshold, string parameter, float duration)
    {
        var transition = from.AddTransition(to);
        transition.hasExitTime = false;
        transition.duration = duration;
        transition.AddCondition(mode, threshold, parameter);
    }

    static AnimatorStateTransition Any(AnimatorStateMachine machine, AnimatorState to, AnimatorConditionMode mode, string parameter, float duration)
    {
        var transition = machine.AddAnyStateTransition(to);
        transition.hasExitTime = false;
        transition.canTransitionToSelf = false;
        transition.duration = duration;
        transition.AddCondition(mode, 0f, parameter);
        return transition;
    }

    static GameObject BuildClipboardPrefab()
    {
        EnsureFolder("Assets/Prefabs", "Characters");
        EnsureFolder("Assets/Materials", "Characters");
        var boardMaterial = Material("Clipboard_Wood", new Color(0.22f, 0.105f, 0.045f), 0.18f);
        var paperMaterial = Material("Clipboard_Paper", new Color(0.73f, 0.69f, 0.57f), 0.06f);
        var metalMaterial = Material("Clipboard_Clip", new Color(0.23f, 0.25f, 0.26f), 0.62f);
        var root = new GameObject("ResearchClipboard");
        Primitive(root.transform, "Board", new Vector3(0f, 0f, 0f), new Vector3(0.38f, 0.022f, 0.52f), boardMaterial);
        Primitive(root.transform, "Paper", new Vector3(0f, -0.015f, 0.012f), new Vector3(0.33f, 0.006f, 0.44f), paperMaterial);
        Primitive(root.transform, "Metal Clip", new Vector3(0f, -0.028f, 0.215f), new Vector3(0.12f, 0.016f, 0.055f), metalMaterial);
        var left = new GameObject("Left Grip"); left.transform.SetParent(root.transform, false); left.transform.localPosition = new Vector3(-0.16f, 0f, -0.12f);
        var right = new GameObject("Right Grip"); right.transform.SetParent(root.transform, false); right.transform.localPosition = new Vector3(0.16f, 0f, -0.12f);
        var prefab = PrefabUtility.SaveAsPrefabAsset(root, ClipboardPath);
        UnityEngine.Object.DestroyImmediate(root);
        return prefab;
    }

    static void Primitive(Transform parent, string name, Vector3 position, Vector3 scale, Material material)
    {
        var item = GameObject.CreatePrimitive(PrimitiveType.Cube);
        item.name = name;
        item.transform.SetParent(parent, false);
        item.transform.localPosition = position;
        item.transform.localScale = scale;
        UnityEngine.Object.DestroyImmediate(item.GetComponent<Collider>());
        item.GetComponent<Renderer>().sharedMaterial = material;
    }

    static Material Material(string name, Color color, float smoothness)
    {
        string path = $"{MaterialFolder}/{name}.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(Shader.Find("Standard")) { name = name };
            AssetDatabase.CreateAsset(material, path);
        }
        material.color = color;
        material.SetFloat("_Smoothness", smoothness);
        EditorUtility.SetDirty(material);
        return material;
    }

    static void InstallScene(string path, RuntimeAnimatorController controller, GameObject clipboard)
    {
        var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
        bool changed = false;
        foreach (var animator in scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Animator>(true)))
        {
            if (!IsSoldier(animator.transform)) continue;
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            var driver = animator.GetComponent<SoldierAnimationDriver>() ?? animator.gameObject.AddComponent<SoldierAnimationDriver>();
            driver.Configure(clipboard);
            EditorUtility.SetDirty(animator);
            EditorUtility.SetDirty(driver);
            changed = true;
        }
        if (changed)
        {
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
    }

    static bool IsSoldier(Transform target)
    {
        for (Transform current = target; current != null; current = current.parent)
        {
            string name = current.name;
            if (name.IndexOf("Soldier", StringComparison.OrdinalIgnoreCase) >= 0 ||
                name.StartsWith("Miller", StringComparison.OrdinalIgnoreCase) ||
                name.StartsWith("Reed", StringComparison.OrdinalIgnoreCase) ||
                name.StartsWith("Cole", StringComparison.OrdinalIgnoreCase) ||
                name.StartsWith("Hayes", StringComparison.OrdinalIgnoreCase)) return true;
        }
        return false;
    }

    static void EnsureFolder(string parent, string name)
    {
        string path = $"{parent}/{name}";
        if (!AssetDatabase.IsValidFolder(path)) AssetDatabase.CreateFolder(parent, name);
    }
}
