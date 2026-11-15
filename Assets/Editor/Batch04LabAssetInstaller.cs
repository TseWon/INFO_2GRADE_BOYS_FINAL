using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class Batch04LabAssetInstaller
{
    private const string SourceRoot = "Assets/Meshy/NewLabAssetsBatch04/Final";
    private const string MaterialDirectory = "Assets/Materials/LabPropsBatch04";
    private const string PrefabDirectory = "Assets/Prefabs/LabPropsBatch04";
    private const string GroupName = "LabProps_Batch04";

    private static readonly string[] AssetNames =
    {
        "lab_centrifuge", "autoclave_sterilizer", "mobile_ventilator", "chemical_fume_hood",
        "cryogenic_freezer", "hazmat_locker", "access_terminal", "surgical_lamp"
    };

    private static readonly float[] TargetSizes = { 0.55f, 1.65f, 1.45f, 2.20f, 2.00f, 2.10f, 0.45f, 2.00f };

    [MenuItem("Tools/INFO Project/Install Batch04 Lab Assets")]
    public static void Install()
    {
        Directory.CreateDirectory(MaterialDirectory);
        Directory.CreateDirectory(PrefabDirectory);
        AssetDatabase.Refresh();

        var prefabPaths = new Dictionary<string, string>();
        for (var i = 0; i < AssetNames.Length; i++)
            prefabPaths[AssetNames[i]] = BuildPrefab(AssetNames[i], TargetSizes[i]);

        PlaceScene("Assets/Scene/SoloScene2.unity", prefabPaths, new[]
        {
            P("lab_centrifuge", -14f, 1.15f, 18.5f, 0f),
            P("chemical_fume_hood", -10.5f, 0.2f, 24f, 180f),
            P("cryogenic_freezer", 12f, 0.2f, 24f, 180f),
            P("hazmat_locker", -17f, 0.2f, 11f, 90f),
            P("access_terminal", -3.5f, 1.3f, 10.5f, 180f),
            P("surgical_lamp", 14f, 1.9f, 18.5f, 0f),
            P("mobile_ventilator", 10f, 0.2f, 15.5f, 225f),
            P("autoclave_sterilizer", 17f, 0.2f, 12f, 270f)
        });

        PlaceScene("Assets/Scene/SoloScene3.unity", prefabPaths, new[]
        {
            P("autoclave_sterilizer", 78f, 0f, -5f, 0f),
            P("mobile_ventilator", 81f, 0f, 4.8f, 180f),
            P("chemical_fume_hood", 88f, 0f, -5.8f, 0f),
            P("cryogenic_freezer", 91f, 0f, 5f, 180f),
            P("hazmat_locker", 76.5f, 0f, 3.8f, 90f),
            P("access_terminal", 84f, 1.35f, 6f, 180f),
            P("surgical_lamp", 84f, 1.9f, -1.5f, 0f),
            P("lab_centrifuge", 79.5f, 1.1f, 0f, 90f)
        });

        PlaceScene("Assets/Scene/SoloScene4.unity", prefabPaths, new[]
        {
            P("lab_centrifuge", -8f, 1.1f, -23f, 90f),
            P("chemical_fume_hood", -15f, 0f, -30f, 90f),
            P("cryogenic_freezer", 14f, 0f, -30f, 270f),
            P("hazmat_locker", -16f, 0f, -14f, 90f),
            P("access_terminal", 0f, 1.35f, -8f, 180f),
            P("autoclave_sterilizer", 79f, 0f, -5f, 0f),
            P("mobile_ventilator", 82f, 0f, 5f, 180f),
            P("surgical_lamp", 84f, 1.9f, -1f, 0f)
        });

        AssetDatabase.SaveAssets();
        Debug.Log("[Batch04] Eight lab prefabs created and placed in SoloScene2, SoloScene3 and SoloScene4.");
    }

    private static string BuildPrefab(string assetName, float targetSize)
    {
        var textureDirectory = $"{SourceRoot}/{assetName}/{assetName}_textures";
        var baseColorPath = $"{textureDirectory}/base_color.png";
        var normalPath = $"{textureDirectory}/normal.png";
        var metallicPath = $"{textureDirectory}/metallic.png";
        var roughnessPath = $"{textureDirectory}/roughness.png";
        var packedPath = $"{textureDirectory}/metallic_smoothness.png";

        BuildMetallicSmoothnessMap(metallicPath, roughnessPath, packedPath);
        ConfigureTexture(baseColorPath, true, false);
        ConfigureTexture(normalPath, false, true);
        ConfigureTexture(metallicPath, false, false);
        ConfigureTexture(roughnessPath, false, false);
        ConfigureTexture(packedPath, false, false);

        var materialPath = $"{MaterialDirectory}/{assetName}_Unity.mat";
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

        var fbxPath = $"{SourceRoot}/{assetName}/{assetName}.fbx";
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
        if (model == null)
            throw new InvalidOperationException($"Batch04 model was not imported: {fbxPath}");

        var root = new GameObject(assetName);
        var instance = PrefabUtility.InstantiatePrefab(model) as GameObject ?? UnityEngine.Object.Instantiate(model);
        instance.name = assetName + "_Model";
        instance.transform.SetParent(root.transform, false);

        var renderers = root.GetComponentsInChildren<Renderer>(true);
        foreach (var renderer in renderers)
            renderer.sharedMaterials = Enumerable.Repeat(material, renderer.sharedMaterials.Length).ToArray();

        var bounds = CombinedBounds(renderers);
        var largestDimension = Mathf.Max(bounds.size.x, Mathf.Max(bounds.size.y, bounds.size.z));
        root.transform.localScale = Vector3.one * (targetSize / Mathf.Max(0.0001f, largestDimension));

        renderers = root.GetComponentsInChildren<Renderer>(true);
        bounds = CombinedBounds(renderers);
        var collider = root.AddComponent<BoxCollider>();
        collider.center = root.transform.InverseTransformPoint(bounds.center);
        collider.size = root.transform.InverseTransformVector(bounds.size);

        var lodGroup = root.AddComponent<LODGroup>();
        lodGroup.SetLODs(new[] { new LOD(0.02f, renderers) });
        lodGroup.RecalculateBounds();

        var prefabPath = $"{PrefabDirectory}/{assetName}.prefab";
        PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        UnityEngine.Object.DestroyImmediate(root);
        return prefabPath;
    }

    private static Bounds CombinedBounds(Renderer[] renderers)
    {
        if (renderers.Length == 0)
            throw new InvalidOperationException("Generated Batch04 model has no renderer.");

        var bounds = renderers[0].bounds;
        for (var i = 1; i < renderers.Length; i++)
            bounds.Encapsulate(renderers[i].bounds);
        return bounds;
    }

    private static void BuildMetallicSmoothnessMap(string metallicPath, string roughnessPath, string outputPath)
    {
        var metallic = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
        var roughness = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
        metallic.LoadImage(File.ReadAllBytes(metallicPath));
        roughness.LoadImage(File.ReadAllBytes(roughnessPath));

        if (metallic.width != roughness.width || metallic.height != roughness.height)
            throw new InvalidOperationException($"Metallic and roughness texture sizes do not match: {metallicPath}");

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

    private static Placement P(string name, float x, float y, float z, float yaw)
        => new Placement(name, new Vector3(x, y, z), new Vector3(0f, yaw, 0f));

    private static void PlaceScene(string scenePath, IReadOnlyDictionary<string, string> prefabPaths, IEnumerable<Placement> placements)
    {
        var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        var existing = scene.GetRootGameObjects().FirstOrDefault(gameObject => gameObject.name == GroupName);
        if (existing != null)
            UnityEngine.Object.DestroyImmediate(existing);

        var group = new GameObject(GroupName);
        foreach (var placement in placements)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPaths[placement.Name]);
            var instance = PrefabUtility.InstantiatePrefab(prefab, scene) as GameObject;
            instance.name = "B04_" + placement.Name;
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
