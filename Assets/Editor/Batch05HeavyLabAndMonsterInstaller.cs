using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class Batch05HeavyLabAndMonsterInstaller
{
    private const string SourceRoot = "Assets/Meshy/HeavyLabAssetsBatch05/Final";
    private const string MaterialDirectory = "Assets/Materials/HeavyLabAssetsBatch05";
    private const string PrefabDirectory = "Assets/Prefabs/HeavyLabAssetsBatch05";
    private const string SceneGroupName = "HeavyLabAssets_Batch05";

    private static readonly string[] AssetNames =
    {
        "industrial_bioreactor", "specimen_ct_scanner", "mass_spectrometer_array",
        "cryogenic_storage_tank", "containment_life_support_unit", "vacuum_filtration_skid"
    };

    private static readonly float[] TargetSizes = { 3.2f, 3.2f, 2.5f, 3.0f, 2.7f, 2.4f };

    [MenuItem("Tools/INFO Project/Install Batch05 Heavy Lab And Monster")]
    public static void Install()
    {
        Directory.CreateDirectory(MaterialDirectory);
        Directory.CreateDirectory(PrefabDirectory);
        Directory.CreateDirectory("Assets/Prefabs/Monsters");
        Directory.CreateDirectory("Assets/Materials/Monsters");
        Directory.CreateDirectory("Assets/Animations/ProjectNullMonster");
        AssetDatabase.Refresh();

        var prefabPaths = new Dictionary<string, string>();
        for (var i = 0; i < AssetNames.Length; i++)
            prefabPaths[AssetNames[i]] = BuildHeavyEquipmentPrefab(AssetNames[i], TargetSizes[i]);

        BuildMonsterPrefab();
        PlaceHeavyEquipment(prefabPaths);
        AssetDatabase.SaveAssets();
        Debug.Log("[Batch05] Heavy laboratory equipment and Project Null Monster rig installed.");
    }

    private static string BuildHeavyEquipmentPrefab(string assetName, float targetSize)
    {
        Material material;
        if (assetName == "vacuum_filtration_skid")
        {
            var materialPath = $"{MaterialDirectory}/{assetName}_Unity.mat";
            material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (material == null)
            {
                material = new Material(Shader.Find("Standard"));
                AssetDatabase.CreateAsset(material, materialPath);
            }

            material.color = new Color(0.16f, 0.19f, 0.21f, 1f);
            material.SetFloat("_Metallic", 0.75f);
            material.SetFloat("_Glossiness", 0.38f);
            EditorUtility.SetDirty(material);
        }
        else
        {
            var textureDirectory = $"{SourceRoot}/{assetName}/{assetName}_textures";
            material = BuildPbrMaterial(
                assetName,
                $"{textureDirectory}/base_color.png",
                $"{textureDirectory}/normal.png",
                $"{textureDirectory}/metallic.png",
                $"{textureDirectory}/roughness.png",
                $"{textureDirectory}/metallic_smoothness.png",
                MaterialDirectory);
        }

        var model = AssetDatabase.LoadAssetAtPath<GameObject>($"{SourceRoot}/{assetName}/{assetName}.fbx");
        if (model == null)
            throw new InvalidOperationException($"Batch05 model not imported: {assetName}");

        var root = new GameObject(assetName);
        var instance = PrefabUtility.InstantiatePrefab(model) as GameObject ?? UnityEngine.Object.Instantiate(model);
        instance.name = assetName + "_Model";
        instance.transform.SetParent(root.transform, false);
        var renderers = root.GetComponentsInChildren<Renderer>(true);
        AssignMaterial(renderers, material);

        var bounds = CombinedBounds(renderers);
        var largest = Mathf.Max(bounds.size.x, Mathf.Max(bounds.size.y, bounds.size.z));
        root.transform.localScale = Vector3.one * (targetSize / Mathf.Max(0.0001f, largest));
        renderers = root.GetComponentsInChildren<Renderer>(true);
        bounds = CombinedBounds(renderers);

        var collider = root.AddComponent<BoxCollider>();
        collider.center = root.transform.InverseTransformPoint(bounds.center);
        collider.size = root.transform.InverseTransformVector(bounds.size);

        var lodGroup = root.AddComponent<LODGroup>();
        lodGroup.SetLODs(new[] { new LOD(0.015f, renderers) });
        lodGroup.RecalculateBounds();

        var prefabPath = $"{PrefabDirectory}/{assetName}.prefab";
        PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        UnityEngine.Object.DestroyImmediate(root);
        return prefabPath;
    }

    private static void BuildMonsterPrefab()
    {
        const string fbxPath = "Assets/Meshy/ProjectNullMonsterRig/Final/ProjectNullMonster_Rigged.fbx";
        var importer = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
        if (importer == null)
            throw new InvalidOperationException("Rigged monster FBX was not imported.");

        if (importer.animationType != ModelImporterAnimationType.Generic || !importer.importAnimation)
        {
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.importAnimation = true;
            importer.SaveAndReimport();
        }

        const string textureRoot = "Assets/Meshy/ProjectNullMonsterRig/Remesh/ProjectNullMonster_Remesh_textures";
        var monsterMaterial = BuildPbrMaterial(
            "ProjectNullMonster",
            textureRoot + "/base_color.png",
            textureRoot + "/normal.png",
            textureRoot + "/metallic.png",
            textureRoot + "/roughness.png",
            textureRoot + "/metallic_smoothness.png",
            "Assets/Materials/Monsters");

        var model = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
        var root = new GameObject("ProjectNullMonster_Rigged");
        var instance = PrefabUtility.InstantiatePrefab(model) as GameObject ?? UnityEngine.Object.Instantiate(model);
        instance.name = "ProjectNullMonster_Model";
        instance.transform.SetParent(root.transform, false);
        if (PrefabUtility.IsPartOfPrefabInstance(instance))
        {
            PrefabUtility.UnpackPrefabInstance(instance, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            instance = root.transform.Find("ProjectNullMonster_Model").gameObject;
        }
        var renderers = root.GetComponentsInChildren<Renderer>(true);
        AssignMaterial(renderers, monsterMaterial);

        var bounds = CombinedBounds(renderers);
        root.transform.localScale = Vector3.one * (3f / Mathf.Max(0.0001f, bounds.size.y));

        var animator = instance.GetComponent<Animator>() ?? instance.AddComponent<Animator>();
        const string controllerPath = "Assets/Animations/ProjectNullMonster/ProjectNullMonster.controller";
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
        if (controller == null)
            controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);

        var clips = AssetDatabase.LoadAllAssetsAtPath(fbxPath)
            .OfType<AnimationClip>()
            .Where(clip => !clip.name.StartsWith("__preview__", StringComparison.OrdinalIgnoreCase))
            .ToArray();
        var idle = clips.FirstOrDefault(clip => clip.name.IndexOf("Idle", StringComparison.OrdinalIgnoreCase) >= 0)
                   ?? clips.FirstOrDefault();
        if (idle != null)
        {
            var clipSettings = AnimationUtility.GetAnimationClipSettings(idle);
            clipSettings.loopTime = true;
            AnimationUtility.SetAnimationClipSettings(idle, clipSettings);
            var stateMachine = controller.layers[0].stateMachine;
            var state = stateMachine.states.Select(child => child.state).FirstOrDefault(existing => existing.name == "Monster_Idle_Test")
                        ?? stateMachine.AddState("Monster_Idle_Test");
            state.motion = idle;
            stateMachine.defaultState = state;
        }
        animator.runtimeAnimatorController = controller;

        var capsule = root.AddComponent<CapsuleCollider>();
        capsule.direction = 1;
        capsule.center = new Vector3(0f, 1.5f, 0f);
        capsule.height = 3f;
        capsule.radius = 1.15f;

        PrefabUtility.SaveAsPrefabAsset(root, "Assets/Prefabs/Monsters/ProjectNullMonster_Rigged.prefab");
        UnityEngine.Object.DestroyImmediate(root);
    }

    private static Material BuildPbrMaterial(
        string assetName, string baseColorPath, string normalPath, string metallicPath,
        string roughnessPath, string packedPath, string destinationDirectory)
    {
        BuildMetallicSmoothnessMap(metallicPath, roughnessPath, packedPath);
        ConfigureTexture(baseColorPath, true, false);
        ConfigureTexture(normalPath, false, true);
        ConfigureTexture(metallicPath, false, false);
        ConfigureTexture(roughnessPath, false, false);
        ConfigureTexture(packedPath, false, false);

        var materialPath = $"{destinationDirectory}/{assetName}_Unity.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        if (material == null)
        {
            material = new Material(Shader.Find("Standard"));
            AssetDatabase.CreateAsset(material, materialPath);
        }

        material.shader = Shader.Find("Standard");
        material.SetTexture("_MainTex", AssetDatabase.LoadAssetAtPath<Texture2D>(baseColorPath));
        material.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath));
        material.SetTexture("_MetallicGlossMap", AssetDatabase.LoadAssetAtPath<Texture2D>(packedPath));
        material.SetFloat("_Metallic", 1f);
        material.SetFloat("_GlossMapScale", 1f);
        material.EnableKeyword("_NORMALMAP");
        material.EnableKeyword("_METALLICGLOSSMAP");
        EditorUtility.SetDirty(material);
        return material;
    }

    private static void BuildMetallicSmoothnessMap(string metallicPath, string roughnessPath, string outputPath)
    {
        var metallic = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
        var roughness = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
        metallic.LoadImage(File.ReadAllBytes(metallicPath));
        roughness.LoadImage(File.ReadAllBytes(roughnessPath));
        if (metallic.width != roughness.width || metallic.height != roughness.height)
            throw new InvalidOperationException($"Texture sizes differ: {metallicPath}");

        var metallicPixels = metallic.GetPixels32();
        var roughnessPixels = roughness.GetPixels32();
        var packedPixels = new Color32[metallicPixels.Length];
        for (var i = 0; i < packedPixels.Length; i++)
            packedPixels[i] = new Color32(metallicPixels[i].r, 0, 0, (byte)(255 - roughnessPixels[i].r));

        var packed = new Texture2D(metallic.width, metallic.height, TextureFormat.RGBA32, false, true);
        packed.SetPixels32(packedPixels);
        packed.Apply();
        File.WriteAllBytes(outputPath, packed.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(metallic);
        UnityEngine.Object.DestroyImmediate(roughness);
        UnityEngine.Object.DestroyImmediate(packed);
        AssetDatabase.ImportAsset(outputPath, ImportAssetOptions.ForceUpdate);
    }

    private static void ConfigureTexture(string path, bool sRgb, bool normalMap)
    {
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null)
            return;
        importer.sRGBTexture = sRgb;
        if (normalMap)
            importer.textureType = TextureImporterType.NormalMap;
        importer.SaveAndReimport();
    }

    private static void AssignMaterial(IEnumerable<Renderer> renderers, Material material)
    {
        foreach (var renderer in renderers)
            renderer.sharedMaterials = Enumerable.Repeat(material, renderer.sharedMaterials.Length).ToArray();
    }

    private static Bounds CombinedBounds(Renderer[] renderers)
    {
        if (renderers.Length == 0)
            throw new InvalidOperationException("Generated model contains no renderer.");
        var bounds = renderers[0].bounds;
        for (var i = 1; i < renderers.Length; i++)
            bounds.Encapsulate(renderers[i].bounds);
        return bounds;
    }

    private static Placement P(string name, float x, float y, float z, float yaw)
        => new Placement(name, new Vector3(x, y, z), new Vector3(0f, yaw, 0f));

    private static void PlaceHeavyEquipment(IReadOnlyDictionary<string, string> prefabPaths)
    {
        PlaceScene("Assets/Scene/SoloScene2.unity", prefabPaths, new[]
        {
            P("industrial_bioreactor", -17f, 0.2f, 28f, 180f),
            P("specimen_ct_scanner", 0f, 0.2f, 27f, 180f),
            P("mass_spectrometer_array", 15f, 0.2f, 27f, 180f),
            P("cryogenic_storage_tank", -18f, 0.2f, 4f, 0f),
            P("containment_life_support_unit", 18f, 0.2f, 4f, 0f),
            P("vacuum_filtration_skid", 0f, 0.2f, 4f, 0f)
        });

        PlaceScene("Assets/Scene/SoloScene3.unity", prefabPaths, new[]
        {
            P("industrial_bioreactor", 77f, 0f, -5.7f, 0f),
            P("specimen_ct_scanner", 84f, 0f, -5.6f, 0f),
            P("mass_spectrometer_array", 91f, 0f, -5.7f, 0f),
            P("cryogenic_storage_tank", 77f, 0f, 5.7f, 180f),
            P("containment_life_support_unit", 91f, 0f, 5.7f, 180f),
            P("vacuum_filtration_skid", 84f, 0f, 5.7f, 180f)
        });

        PlaceScene("Assets/Scene/SoloScene4.unity", prefabPaths, new[]
        {
            P("industrial_bioreactor", -16f, 0f, -34f, 0f),
            P("specimen_ct_scanner", 0f, 0f, -34f, 0f),
            P("mass_spectrometer_array", 16f, 0f, -34f, 0f),
            P("cryogenic_storage_tank", -15f, 0f, -12f, 180f),
            P("containment_life_support_unit", 15f, 0f, -12f, 180f),
            P("vacuum_filtration_skid", 0f, 0f, -12f, 180f)
        });
    }

    private static void PlaceScene(string scenePath, IReadOnlyDictionary<string, string> prefabPaths, IEnumerable<Placement> placements)
    {
        var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        var existing = scene.GetRootGameObjects().FirstOrDefault(gameObject => gameObject.name == SceneGroupName);
        if (existing != null)
            UnityEngine.Object.DestroyImmediate(existing);

        var group = new GameObject(SceneGroupName);
        foreach (var placement in placements)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPaths[placement.Name]);
            var instance = PrefabUtility.InstantiatePrefab(prefab, scene) as GameObject;
            instance.name = "B05_" + placement.Name;
            instance.transform.SetParent(group.transform);
            instance.transform.position = placement.Position;
            instance.transform.eulerAngles = placement.Rotation;
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    private readonly struct Placement
    {
        public readonly string Name;
        public readonly Vector3 Position;
        public readonly Vector3 Rotation;

        public Placement(string name, Vector3 position, Vector3 rotation)
        {
            Name = name;
            Position = position;
            Rotation = rotation;
        }
    }
}
