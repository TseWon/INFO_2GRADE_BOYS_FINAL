using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

public static class AnimationAudit
{
    [Serializable]
    public sealed class AssetReport
    {
        public string path;
        public string animationType;
        public string avatarSetup;
        public bool importAnimation;
        public string[] clips;
        public string[] avatars;
        public int transformCount;
        public int skinnedMeshCount;
        public int boneCount;
    }

    [Serializable]
    public sealed class Report
    {
        public AssetReport[] assets;
        public string[] audioAssets;
        public string[] animatorControllers;
    }

    public static string Run()
    {
        var paths = new[]
        {
            "Assets/Characters/Companions/TacticalSoldier/TacticalSoldier_Rigged.fbx",
            "Assets/Characters/Companions/TacticalSoldier/TacticalSoldier_Walk.fbx",
            "Assets/Characters/Companions/TacticalSoldier/TacticalSoldier_Run.fbx",
            "Assets/Characters/Companions/ModernSoldier/ModernSoldier_Rigged.fbx",
            "Assets/Characters/Companions/ModernSoldier/ModernSoldier_Walk.fbx",
            "Assets/Characters/Companions/ModernSoldier/ModernSoldier_Run.fbx",
            "Assets/Characters/Companions/CallOfDutySoldier/CallOfDutySoldier_Rigged.fbx",
            "Assets/Characters/Companions/CallOfDutySoldier/CallOfDutySoldier_Walk.fbx",
            "Assets/Characters/Companions/CallOfDutySoldier/CallOfDutySoldier_Run.fbx",
            "Assets/Characters/Companions/ModernSoldierGrey/ModernSoldierGrey_Rigged.fbx",
            "Assets/Meshy/ProjectNullMonsterRig/Final/ProjectNullMonster_Rigged.fbx"
        };

        var builder = new StringBuilder();
        foreach (var item in paths.Select(Inspect))
        {
            builder.AppendLine($"ASSET {item.path}");
            builder.AppendLine($"  rig={item.animationType} avatarSetup={item.avatarSetup} importAnimation={item.importAnimation}");
            builder.AppendLine($"  hierarchy transforms={item.transformCount} skinnedMeshes={item.skinnedMeshCount} uniqueBones={item.boneCount}");
            builder.AppendLine($"  avatars=[{string.Join(", ", item.avatars)}]");
            builder.AppendLine($"  clips=[{string.Join(", ", item.clips)}]");
        }
        builder.AppendLine("AUDIO " + string.Join(", ", AssetDatabase.FindAssets("t:AudioClip")
            .Select(AssetDatabase.GUIDToAssetPath).Where(p => p.StartsWith("Assets/"))));
        builder.AppendLine("CONTROLLERS " + string.Join(", ", AssetDatabase.FindAssets("t:AnimatorController")
            .Select(AssetDatabase.GUIDToAssetPath)));
        return builder.ToString();
    }

    private static AssetReport Inspect(string path)
    {
        var importer = AssetImporter.GetAtPath(path) as ModelImporter;
        var all = AssetDatabase.LoadAllAssetsAtPath(path);
        var root = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        var renderers = root != null ? root.GetComponentsInChildren<SkinnedMeshRenderer>(true) : Array.Empty<SkinnedMeshRenderer>();
        return new AssetReport
        {
            path = path,
            animationType = importer != null ? importer.animationType.ToString() : "MissingImporter",
            avatarSetup = importer != null ? importer.avatarSetup.ToString() : "MissingImporter",
            importAnimation = importer != null && importer.importAnimation,
            clips = all.OfType<AnimationClip>().Where(c => !c.name.StartsWith("__preview__"))
                .Select(c => $"{c.name}|{c.length:F3}s|loop:{c.isLooping}|legacy:{c.legacy}").ToArray(),
            avatars = all.OfType<Avatar>().Select(a => $"{a.name}|valid:{a.isValid}|human:{a.isHuman}").ToArray(),
            transformCount = root != null ? root.GetComponentsInChildren<Transform>(true).Length : 0,
            skinnedMeshCount = renderers.Length,
            boneCount = renderers.SelectMany(r => r.bones ?? Array.Empty<Transform>()).Where(b => b != null).Distinct().Count()
        };
    }
}
