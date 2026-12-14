using System;
using System.Linq;
using System.Text;
using HollowCreek;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class VerifyAnimationInstall
{
    public static void RunBatch()
    {
        try
        {
            Debug.Log("ANIMATION_VERIFY_BEGIN\n" + Run() + "ANIMATION_VERIFY_END");
            EditorApplication.Exit(0);
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
            EditorApplication.Exit(1);
        }
    }

    public static string Run()
    {
        var output = new StringBuilder();
        string[] soldierPaths =
        {
            "Assets/Animations/Soldiers/FBX/Soldier_Idle.fbx",
            "Assets/Animations/Soldiers/FBX/Soldier_DocumentIdle.fbx",
            "Assets/Animations/Soldiers/FBX/Soldier_DocumentInspect.fbx",
            "Assets/Animations/Soldiers/FBX/Soldier_LookAround.fbx",
            "Assets/Characters/Companions/TacticalSoldier/TacticalSoldier_Walk.fbx",
            "Assets/Characters/Companions/TacticalSoldier/TacticalSoldier_Run.fbx"
        };
        foreach (string path in soldierPaths) Asset(output, path);
        foreach (string path in AssetDatabase.FindAssets("t:Model", new[] { "Assets/Animations/ProjectNullMonster/FBX" })
                     .Select(AssetDatabase.GUIDToAssetPath).OrderBy(path => path)) Asset(output, path);
        Controller(output, "Assets/Animations/Soldiers/CompanionSoldiers.controller");
        Controller(output, "Assets/Animations/ProjectNullMonster/ProjectNullMonster.controller");
        output.AppendLine("CLIPBOARD " + (AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Characters/ResearchClipboard.prefab") != null));

        var setup = EditorSceneManager.GetSceneManagerSetup();
        try
        {
            for (int i = 1; i <= 5; i++)
            {
                string path = $"Assets/Scene/SoloScene{i}.unity";
                var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                var roots = scene.GetRootGameObjects();
                int soldiers = roots.Sum(root => root.GetComponentsInChildren<SoldierAnimationDriver>(true).Length);
                int monsters = roots.Sum(root => root.GetComponentsInChildren<ProjectNullAnimationDriver>(true).Length);
                int ventFx = roots.Sum(root => root.GetComponentsInChildren<ProjectNullVentPursuitFX>(true).Length);
                output.AppendLine($"SCENE SoloScene{i} soldierDrivers={soldiers} monsterDrivers={monsters} ventFx={ventFx}");
            }
        }
        finally
        {
            if (setup.Length > 0) EditorSceneManager.RestoreSceneManagerSetup(setup);
        }
        return output.ToString();
    }

    static void Asset(StringBuilder output, string path)
    {
        var importer = AssetImporter.GetAtPath(path) as ModelImporter;
        var assets = AssetDatabase.LoadAllAssetsAtPath(path);
        var avatars = assets.OfType<Avatar>().Select(a => $"{a.name}:valid={a.isValid}:human={a.isHuman}");
        var clips = assets.OfType<AnimationClip>().Where(c => !c.name.StartsWith("__preview__"))
            .Select(c => $"{c.name}:{c.length:F2}s:loop={c.isLooping}:human={c.humanMotion}");
        output.AppendLine($"ASSET {path} rig={importer?.animationType} avatars=[{string.Join(",", avatars)}] clips=[{string.Join(",", clips)}]");
    }

    static void Controller(StringBuilder output, string path)
    {
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
        if (controller == null)
        {
            output.AppendLine("CONTROLLER MISSING " + path);
            return;
        }
        string parameters = string.Join(",", controller.parameters.Select(p => p.name + ":" + p.type));
        string states = string.Join(",", controller.layers.SelectMany(l => l.stateMachine.states).Select(s => s.state.name + "=" + (s.state.motion != null ? s.state.motion.name : "null")));
        output.AppendLine($"CONTROLLER {path} params=[{parameters}] states=[{states}]");
    }
}
