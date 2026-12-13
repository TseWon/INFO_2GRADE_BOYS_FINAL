using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class ApplyMeshyHQPropReplacements
{
    private const string ExpansionRoot = "Assets/Environment/LaboratoryPropExpansion";
    private const string CleanModelRoot = ExpansionRoot + "/MeshyHQ_Cleaned";
    private const string DownloadRoot = ExpansionRoot + "/MeshyHQ";
    private const string MaterialRoot = ExpansionRoot + "/MaterialsHQ";

    private sealed class Spec
    {
        public string Name;
        public float Height;
        public Spec(string name, float height) { Name = name; Height = height; }
    }

    private static readonly Spec[] Specs =
    {
        new Spec("VacuumPump", 0.68f),
        new Spec("LiquidNitrogenDewar", 1.15f),
        new Spec("InstrumentTrolley", 1.05f),
        new Spec("OxygenCylinderRack", 1.20f),
    };

    public static string All()
    {
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        EnsureFolder(MaterialRoot);

        var report = new List<string>();
        foreach (var spec in Specs)
            report.Add(ReplacePrefab(spec));

        string[] scenes =
        {
            "Assets/Scene/SoloScene2.unity",
            "Assets/Scene/SoloScene3.unity",
            "Assets/Scene/SoloScene4.unity"
        };

        foreach (var scenePath in scenes)
        {
            var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            report.Add($"Saved {scenePath}");
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        return string.Join("\n", report);
    }

    private static string ReplacePrefab(Spec spec)
    {
        string modelPath = $"{CleanModelRoot}/{spec.Name}_HQ_Cleaned.fbx";
        string texturePath = $"{DownloadRoot}/{spec.Name}/{spec.Name}_Meshy_base_color.png";
        string materialPath = $"{MaterialRoot}/M_{spec.Name}_MeshyHQ.mat";
        string prefabPath = $"{ExpansionRoot}/Prefabs/{spec.Name}.prefab";

        var model = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
        if (model == null) throw new InvalidOperationException($"Missing model: {modelPath}");
        var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
        if (texture == null) throw new InvalidOperationException($"Missing texture: {texturePath}");

        var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        if (material == null)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            if (shader == null) throw new InvalidOperationException("No compatible Lit shader found.");
            material = new Material(shader) { name = $"M_{spec.Name}_MeshyHQ" };
            AssetDatabase.CreateAsset(material, materialPath);
        }
        material.SetTexture("_BaseMap", texture);
        if (material.HasProperty("_MainTex")) material.SetTexture("_MainTex", texture);
        if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", 0.15f);
        if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", 0.42f);
        EditorUtility.SetDirty(material);

        var root = new GameObject(spec.Name);
        var instance = PrefabUtility.InstantiatePrefab(model) as GameObject;
        if (instance == null) throw new InvalidOperationException($"Could not instantiate {modelPath}");
        instance.name = spec.Name + "_MeshyHQ_Model";
        instance.transform.SetParent(root.transform, false);
        instance.transform.localPosition = Vector3.zero;
        instance.transform.localRotation = Quaternion.identity;
        instance.transform.localScale = Vector3.one;

        foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
        {
            var mats = new Material[Math.Max(1, renderer.sharedMaterials.Length)];
            for (int i = 0; i < mats.Length; i++) mats[i] = material;
            renderer.sharedMaterials = mats;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            renderer.receiveShadows = true;
        }

        Bounds bounds = CalculateBounds(root);
        if (bounds.size.y < 0.0001f) throw new InvalidOperationException($"Invalid bounds for {spec.Name}");
        float uniform = spec.Height / bounds.size.y;
        instance.transform.localScale = Vector3.one * uniform;
        bounds = CalculateBounds(root);
        instance.transform.position += new Vector3(-bounds.center.x, -bounds.min.y, -bounds.center.z);
        bounds = CalculateBounds(root);

        var collider = root.AddComponent<BoxCollider>();
        collider.center = root.transform.InverseTransformPoint(bounds.center);
        collider.size = bounds.size;

        var saved = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        UnityEngine.Object.DestroyImmediate(root);
        if (saved == null) throw new InvalidOperationException($"Failed to save prefab: {prefabPath}");

        int triangles = model.GetComponentsInChildren<MeshFilter>(true)
            .Where(mf => mf.sharedMesh != null)
            .Sum(mf => mf.sharedMesh.triangles.Length / 3);
        return $"Replaced {spec.Name}: {bounds.size:F2}, {triangles:N0} triangles";
    }

    private static Bounds CalculateBounds(GameObject root)
    {
        var renderers = root.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0) return new Bounds(root.transform.position, Vector3.zero);
        var bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
        return bounds;
    }

    private static void EnsureFolder(string path)
    {
        var parts = path.Split('/');
        string current = parts[0];
        for (int i = 1; i < parts.Length; i++)
        {
            string next = current + "/" + parts[i];
            if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(current, parts[i]);
            current = next;
        }
    }
}
