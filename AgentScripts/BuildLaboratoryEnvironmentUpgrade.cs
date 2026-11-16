using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

public static class BuildLaboratoryEnvironmentUpgrade
{
    private const string RootFolder = "Assets/Environment/LaboratoryUpgrade";
    private const string TextureFolder = RootFolder + "/Textures";
    private const string MaterialFolder = RootFolder + "/Materials";
    private const string PrefabFolder = RootFolder + "/Prefabs";
    private const string MeshFolder = RootFolder + "/GeneratedMeshes";

    private static Material wallTile;
    private static Material floorTile;
    private static Material ceilingTile;
    private static Material darkMetal;
    private static Material lightMetal;
    private static Material hazardYellow;
    private static Material medicalRed;
    private static Material pipeBlue;
    private static Material rubber;
    private static Material ledGlow;
    private static Material sensorGlow;

    private static readonly Dictionary<string, GameObject> prefabs = new Dictionary<string, GameObject>();

    public static string Run()
    {
        var active = SceneManager.GetActiveScene();
        if (active.isDirty)
            return "REFUSED: active scene has unsaved changes: " + active.path;

        string restorePath = active.path;
        EnsureFolders();
        CreateTexturesAndMaterials();
        CreatePrefabs();

        string[] scenes =
        {
            "Assets/Scene/SoloScene2.unity",
            "Assets/Scene/SoloScene3.unity",
            "Assets/Scene/SoloScene4.unity"
        };

        var report = new StringBuilder();
        try
        {
            foreach (string scenePath in scenes)
            {
                Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
                var existing = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "Laboratory Environment Upgrade");
                if (existing != null)
                    UnityEngine.Object.DestroyImmediate(existing);

                var root = new GameObject("Laboratory Environment Upgrade");
                SceneManager.MoveGameObjectToScene(root, scene);

                var surfaces = new GameObject("Architectural Tiles");
                surfaces.transform.SetParent(root.transform, false);
                var lighting = new GameObject("Ceiling LED Network");
                lighting.transform.SetParent(root.transform, false);
                var props = new GameObject("Laboratory Fixtures & Missing Props");
                props.transform.SetParent(root.transform, false);

                int surfaceCount = BuildSurfaceOverlays(scene, surfaces.transform, scenePath.EndsWith("SoloScene2.unity"));
                int ledCount = PlaceLights(scene, lighting.transform, scenePath);
                int propCount = PlaceProps(scene, props.transform, scenePath);

                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                report.AppendLine($"{scenePath}: surfaces={surfaceCount}, LED={ledCount}, props={propCount}");
            }
        }
        finally
        {
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            if (!string.IsNullOrEmpty(restorePath))
                EditorSceneManager.OpenScene(restorePath, OpenSceneMode.Single);
        }

        return report.ToString();
    }

    private static void EnsureFolders()
    {
        EnsureFolder("Assets/Environment", "LaboratoryUpgrade");
        EnsureFolder(RootFolder, "Textures");
        EnsureFolder(RootFolder, "Materials");
        EnsureFolder(RootFolder, "Prefabs");
        EnsureFolder(RootFolder, "GeneratedMeshes");
    }

    private static void EnsureFolder(string parent, string child)
    {
        string path = parent + "/" + child;
        if (!AssetDatabase.IsValidFolder(path))
            AssetDatabase.CreateFolder(parent, child);
    }

    private static void CreateTexturesAndMaterials()
    {
        var wall = CreatePatternTexture("LabWallTiles", 512, (x, y) =>
        {
            int gx = x % 128, gy = y % 128;
            bool grout = gx < 5 || gy < 5;
            float n = Hash01(x, y) * 0.055f;
            float edge = (gx < 13 || gy < 13 || gx > 116 || gy > 116) ? -0.035f : 0f;
            if (grout) return new Color(0.18f + n, 0.21f + n, 0.21f + n, 1f);
            float stain = Hash01(x / 11, y / 17) > 0.975f ? -0.15f : 0f;
            return new Color(0.61f + n + edge + stain, 0.67f + n + edge + stain, 0.66f + n + edge + stain, 1f);
        });

        var floor = CreatePatternTexture("LabResinFloorTiles", 512, (x, y) =>
        {
            int gx = x % 96, gy = y % 96;
            bool seam = gx < 4 || gy < 4;
            float n = Hash01(x, y) * 0.045f;
            if (seam) return new Color(0.035f, 0.055f, 0.06f, 1f);
            float fleck = Hash01(x * 3, y * 5) > 0.992f ? 0.18f : 0f;
            return new Color(0.11f + n + fleck, 0.16f + n + fleck, 0.17f + n + fleck, 1f);
        });

        var ceiling = CreatePatternTexture("LabCeilingPanels", 512, (x, y) =>
        {
            int gx = x % 128, gy = y % 64;
            bool seam = gx < 5 || gy < 5;
            float n = Hash01(x, y) * 0.035f;
            if (seam) return new Color(0.12f, 0.14f, 0.15f, 1f);
            bool perforation = (gx % 17 < 2) && (gy % 17 < 2);
            return perforation ? new Color(0.24f, 0.27f, 0.28f, 1f) : new Color(0.48f + n, 0.52f + n, 0.52f + n, 1f);
        });

        wallTile = CreateMaterial("M_LabWall_CeramicTile", new Color(0.92f, 0.96f, 0.95f), 0.05f, 0.42f, wall);
        floorTile = CreateMaterial("M_LabFloor_ResinTile", new Color(0.72f, 0.82f, 0.82f), 0.15f, 0.58f, floor);
        ceilingTile = CreateMaterial("M_LabCeiling_Panel", new Color(0.82f, 0.86f, 0.85f), 0.22f, 0.38f, ceiling);
        darkMetal = CreateMaterial("M_Lab_DarkMetal", new Color(0.075f, 0.09f, 0.10f), 0.76f, 0.44f, null);
        lightMetal = CreateMaterial("M_Lab_LightMetal", new Color(0.42f, 0.46f, 0.47f), 0.68f, 0.5f, null);
        hazardYellow = CreateMaterial("M_Lab_HazardYellow", new Color(0.82f, 0.53f, 0.06f), 0.22f, 0.38f, null);
        medicalRed = CreateMaterial("M_Lab_EmergencyRed", new Color(0.58f, 0.035f, 0.025f), 0.12f, 0.32f, null);
        pipeBlue = CreateMaterial("M_Lab_GasPipeBlue", new Color(0.055f, 0.23f, 0.42f), 0.55f, 0.48f, null);
        rubber = CreateMaterial("M_Lab_Rubber", new Color(0.025f, 0.03f, 0.035f), 0f, 0.18f, null);
        ledGlow = CreateMaterial("M_Lab_LEDGlow", new Color(0.8f, 0.94f, 1f), 0f, 0.75f, null, new Color(2.1f, 3.4f, 4.6f));
        sensorGlow = CreateMaterial("M_Lab_SensorGlow", new Color(0.15f, 0.8f, 0.55f), 0f, 0.65f, null, new Color(0.25f, 3.2f, 1.5f));
    }

    private static Texture2D CreatePatternTexture(string name, int size, Func<int, int, Color> pixel)
    {
        string assetPath = TextureFolder + "/" + name + ".png";
        string fullPath = Path.GetFullPath(assetPath);
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false, false);
        var pixels = new Color[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                pixels[y * size + x] = pixel(x, y);
        tex.SetPixels(pixels);
        tex.Apply();
        File.WriteAllBytes(fullPath, tex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
        var importer = (TextureImporter)AssetImporter.GetAtPath(assetPath);
        importer.wrapMode = TextureWrapMode.Repeat;
        importer.filterMode = FilterMode.Bilinear;
        importer.textureCompression = TextureImporterCompression.CompressedHQ;
        importer.mipmapEnabled = true;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
    }

    private static float Hash01(int x, int y)
    {
        unchecked
        {
            uint h = (uint)(x * 374761393 + y * 668265263);
            h = (h ^ (h >> 13)) * 1274126177u;
            return (h & 0x00ffffff) / 16777215f;
        }
    }

    private static Material CreateMaterial(string name, Color color, float metallic, float smoothness, Texture texture, Color? emission = null)
    {
        string path = MaterialFolder + "/" + name + ".mat";
        var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(shader) { name = name };
            AssetDatabase.CreateAsset(mat, path);
        }
        else
        {
            mat.shader = shader;
        }

        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
        if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
        if (texture != null)
        {
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", texture);
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", texture);
        }
        if (emission.HasValue)
        {
            mat.EnableKeyword("_EMISSION");
            if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", emission.Value);
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        }
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static void CreatePrefabs()
    {
        BuildPrefab("LED_CeilingPanel", root =>
        {
            AddCube(root, "Graphite housing", new Vector3(0, 0, 0), new Vector3(1.8f, 0.10f, 0.48f), darkMetal);
            AddCube(root, "LED diffuser", new Vector3(0, -0.075f, 0), new Vector3(1.52f, 0.05f, 0.33f), ledGlow);
            var lightGo = new GameObject("LED practical light");
            lightGo.transform.SetParent(root, false);
            lightGo.transform.localPosition = new Vector3(0, -0.18f, 0);
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(0.72f, 0.88f, 1f);
            light.intensity = 5.0f;
            light.range = 7.5f;
            light.shadows = LightShadows.None;
        });

        BuildPrefab("WallUtilityCabinet", root =>
        {
            AddCube(root, "Cabinet shell", Vector3.zero, new Vector3(1.15f, 1.35f, 0.32f), lightMetal);
            AddCube(root, "Inset door", new Vector3(0, 0, -0.18f), new Vector3(1.0f, 1.18f, 0.035f), wallTile);
            AddCube(root, "Door handle", new Vector3(0.38f, 0, -0.22f), new Vector3(0.06f, 0.35f, 0.06f), darkMetal);
            AddCube(root, "Hazard stripe", new Vector3(0, -0.48f, -0.225f), new Vector3(0.76f, 0.09f, 0.04f), hazardYellow);
        });

        BuildPrefab("EmergencyPowerBox", root =>
        {
            AddCube(root, "Power enclosure", Vector3.zero, new Vector3(0.74f, 1.0f, 0.30f), darkMetal);
            AddCube(root, "Red access panel", new Vector3(0, 0, -0.17f), new Vector3(0.62f, 0.82f, 0.045f), medicalRed);
            AddCube(root, "Breaker rail", new Vector3(0, 0.1f, -0.205f), new Vector3(0.42f, 0.12f, 0.035f), lightMetal);
            AddSphere(root, "Status lamp", new Vector3(0.22f, 0.34f, -0.23f), new Vector3(0.07f, 0.07f, 0.04f), sensorGlow);
        });

        BuildPrefab("CleanroomAirFilter", root =>
        {
            AddCube(root, "Filter cassette", Vector3.zero, new Vector3(2.2f, 0.12f, 1.1f), lightMetal);
            for (int i = -4; i <= 4; i++)
                AddCube(root, "Filter grille " + i, new Vector3(i * 0.22f, -0.075f, 0), new Vector3(0.035f, 0.025f, 0.92f), darkMetal);
        });

        BuildPrefab("CeilingCableTray", root =>
        {
            AddCube(root, "Left tray rail", new Vector3(-0.43f, 0, 0), new Vector3(0.08f, 0.18f, 4.0f), darkMetal);
            AddCube(root, "Right tray rail", new Vector3(0.43f, 0, 0), new Vector3(0.08f, 0.18f, 4.0f), darkMetal);
            for (int i = -4; i <= 4; i++)
                AddCube(root, "Tray rung " + i, new Vector3(0, -0.04f, i * 0.45f), new Vector3(0.86f, 0.06f, 0.055f), lightMetal);
        });

        BuildPrefab("LabGasPipeRack", root =>
        {
            AddCube(root, "Back rail", new Vector3(0, 0, 0.12f), new Vector3(2.7f, 1.3f, 0.08f), darkMetal);
            for (int i = 0; i < 3; i++)
            {
                Material m = i == 0 ? pipeBlue : (i == 1 ? hazardYellow : medicalRed);
                AddCylinder(root, "Service pipe " + (i + 1), new Vector3(0, 0.36f - i * 0.36f, 0), new Vector3(0.12f, 1.30f, 0.12f), new Vector3(0, 0, 90), m);
                AddCylinder(root, "Valve " + (i + 1), new Vector3(0.82f, 0.36f - i * 0.36f, -0.10f), new Vector3(0.19f, 0.045f, 0.19f), new Vector3(90, 0, 0), darkMetal);
            }
        });

        BuildPrefab("RollingLabStool", root =>
        {
            AddCylinder(root, "Padded seat", new Vector3(0, 0.78f, 0), new Vector3(0.48f, 0.11f, 0.48f), Vector3.zero, rubber);
            AddCylinder(root, "Stem", new Vector3(0, 0.42f, 0), new Vector3(0.10f, 0.34f, 0.10f), Vector3.zero, lightMetal);
            for (int i = 0; i < 5; i++)
            {
                float a = i * Mathf.PI * 2f / 5f;
                var p = new Vector3(Mathf.Cos(a) * 0.33f, 0.13f, Mathf.Sin(a) * 0.33f);
                AddCube(root, "Caster arm " + i, p, new Vector3(0.48f, 0.055f, 0.08f), lightMetal).transform.localEulerAngles = new Vector3(0, -a * Mathf.Rad2Deg, 0);
                AddSphere(root, "Caster " + i, p + new Vector3(Mathf.Cos(a) * 0.18f, -0.09f, Mathf.Sin(a) * 0.18f), new Vector3(0.10f, 0.10f, 0.08f), rubber);
            }
        });

        BuildPrefab("SealedSupplyCrate", root =>
        {
            AddCube(root, "Crate body", Vector3.zero, new Vector3(1.35f, 0.72f, 0.88f), darkMetal);
            AddCube(root, "Crate lid", new Vector3(0, 0.40f, 0), new Vector3(1.42f, 0.10f, 0.95f), lightMetal);
            AddCube(root, "Front caution band", new Vector3(0, 0.05f, -0.46f), new Vector3(0.92f, 0.15f, 0.04f), hazardYellow);
            AddCube(root, "Left clasp", new Vector3(-0.42f, 0.26f, -0.50f), new Vector3(0.13f, 0.25f, 0.05f), lightMetal);
            AddCube(root, "Right clasp", new Vector3(0.42f, 0.26f, -0.50f), new Vector3(0.13f, 0.25f, 0.05f), lightMetal);
        });

        BuildPrefab("WallSensorCluster", root =>
        {
            AddCube(root, "Sensor backplate", Vector3.zero, new Vector3(0.72f, 0.58f, 0.14f), darkMetal);
            AddSphere(root, "Camera lens", new Vector3(-0.18f, 0.06f, -0.11f), new Vector3(0.20f, 0.20f, 0.10f), lightMetal);
            AddSphere(root, "Green scan eye", new Vector3(-0.18f, 0.06f, -0.18f), new Vector3(0.08f, 0.08f, 0.04f), sensorGlow);
            for (int i = 0; i < 3; i++)
                AddCube(root, "Telemetry bar " + i, new Vector3(0.20f, 0.15f - i * 0.14f, -0.09f), new Vector3(0.23f, 0.045f, 0.04f), i == 0 ? sensorGlow : lightMetal);
        });

        BuildPrefab("FloorDrain", root =>
        {
            AddCylinder(root, "Drain ring", Vector3.zero, new Vector3(0.72f, 0.035f, 0.72f), Vector3.zero, darkMetal);
            for (int i = -3; i <= 3; i++)
                AddCube(root, "Drain slot " + i, new Vector3(i * 0.085f, 0.04f, 0), new Vector3(0.035f, 0.025f, 0.52f), lightMetal);
        });

        BuildPrefab("ModularLabBench", root =>
        {
            AddCube(root, "Worktop", new Vector3(0, 0.92f, 0), new Vector3(2.8f, 0.12f, 0.9f), wallTile);
            AddCube(root, "Back service rail", new Vector3(0, 1.28f, 0.37f), new Vector3(2.8f, 0.65f, 0.08f), darkMetal);
            AddCube(root, "Left pedestal", new Vector3(-1.05f, 0.46f, 0), new Vector3(0.58f, 0.86f, 0.78f), lightMetal);
            AddCube(root, "Right pedestal", new Vector3(1.05f, 0.46f, 0), new Vector3(0.58f, 0.86f, 0.78f), lightMetal);
            for (int i = 0; i < 3; i++)
            {
                AddCube(root, "Drawer L " + i, new Vector3(-1.05f, 0.66f - i * 0.25f, -0.405f), new Vector3(0.48f, 0.17f, 0.04f), darkMetal);
                AddCube(root, "Drawer R " + i, new Vector3(1.05f, 0.66f - i * 0.25f, -0.405f), new Vector3(0.48f, 0.17f, 0.04f), darkMetal);
            }
            AddSphere(root, "Sample vessel A", new Vector3(-0.35f, 1.08f, 0), new Vector3(0.16f, 0.28f, 0.16f), pipeBlue);
            AddSphere(root, "Sample vessel B", new Vector3(0.05f, 1.06f, 0.12f), new Vector3(0.13f, 0.24f, 0.13f), medicalRed);
        });

        BuildPrefab("MobileInstrumentCart", root =>
        {
            AddCube(root, "Lower shelf", new Vector3(0, 0.38f, 0), new Vector3(1.1f, 0.08f, 0.72f), lightMetal);
            AddCube(root, "Upper shelf", new Vector3(0, 0.92f, 0), new Vector3(1.1f, 0.08f, 0.72f), lightMetal);
            for (float x = -0.48f; x <= 0.48f; x += 0.96f)
                for (float z = -0.28f; z <= 0.28f; z += 0.56f)
                {
                    AddCube(root, "Cart post", new Vector3(x, 0.62f, z), new Vector3(0.06f, 0.62f, 0.06f), darkMetal);
                    AddSphere(root, "Cart caster", new Vector3(x, 0.06f, z), new Vector3(0.12f, 0.12f, 0.08f), rubber);
                }
            AddCube(root, "Instrument body", new Vector3(0, 1.18f, 0.06f), new Vector3(0.72f, 0.42f, 0.48f), darkMetal);
            AddCube(root, "Instrument screen", new Vector3(0, 1.21f, -0.205f), new Vector3(0.48f, 0.23f, 0.03f), sensorGlow);
        });

        BuildPrefab("SampleStorageRack", root =>
        {
            AddCube(root, "Rack left", new Vector3(-0.82f, 1.15f, 0), new Vector3(0.10f, 2.3f, 0.62f), darkMetal);
            AddCube(root, "Rack right", new Vector3(0.82f, 1.15f, 0), new Vector3(0.10f, 2.3f, 0.62f), darkMetal);
            for (int row = 0; row < 4; row++)
            {
                float y = 0.30f + row * 0.58f;
                AddCube(root, "Shelf " + row, new Vector3(0, y, 0), new Vector3(1.74f, 0.07f, 0.66f), lightMetal);
                for (int col = 0; col < 4; col++)
                {
                    Material m = (row + col) % 3 == 0 ? hazardYellow : ((row + col) % 3 == 1 ? pipeBlue : medicalRed);
                    AddCube(root, $"Sample box {row}-{col}", new Vector3(-0.60f + col * 0.40f, y + 0.17f, 0), new Vector3(0.31f, 0.26f, 0.48f), m);
                }
            }
        });

        BuildPrefab("DeconPartition", root =>
        {
            AddCube(root, "Partition panel", new Vector3(0, 1.15f, 0), new Vector3(2.4f, 2.25f, 0.10f), wallTile);
            AddCube(root, "Top frame", new Vector3(0, 2.28f, 0), new Vector3(2.55f, 0.10f, 0.16f), darkMetal);
            AddCube(root, "Left frame", new Vector3(-1.22f, 1.15f, 0), new Vector3(0.10f, 2.35f, 0.16f), darkMetal);
            AddCube(root, "Right frame", new Vector3(1.22f, 1.15f, 0), new Vector3(0.10f, 2.35f, 0.16f), darkMetal);
            AddCube(root, "Safety stripe", new Vector3(0, 0.32f, -0.08f), new Vector3(2.25f, 0.16f, 0.04f), hazardYellow);
            AddCube(root, "Left foot", new Vector3(-0.85f, 0.06f, 0), new Vector3(0.65f, 0.12f, 0.7f), darkMetal);
            AddCube(root, "Right foot", new Vector3(0.85f, 0.06f, 0), new Vector3(0.65f, 0.12f, 0.7f), darkMetal);
        });
    }

    private static void BuildPrefab(string name, Action<Transform> build)
    {
        Scene preview = EditorSceneManager.NewPreviewScene();
        var root = new GameObject(name);
        SceneManager.MoveGameObjectToScene(root, preview);
        build(root.transform);
        string path = PrefabFolder + "/" + name + ".prefab";
        PrefabUtility.SaveAsPrefabAsset(root, path);
        EditorSceneManager.ClosePreviewScene(preview);
        prefabs[name] = AssetDatabase.LoadAssetAtPath<GameObject>(path);
    }

    private static GameObject AddCube(Transform parent, string name, Vector3 localPosition, Vector3 localScale, Material material)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPosition;
        go.transform.localScale = localScale;
        RemoveCollider(go);
        go.GetComponent<Renderer>().sharedMaterial = material;
        return go;
    }

    private static GameObject AddSphere(Transform parent, string name, Vector3 localPosition, Vector3 localScale, Material material)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPosition;
        go.transform.localScale = localScale;
        RemoveCollider(go);
        go.GetComponent<Renderer>().sharedMaterial = material;
        return go;
    }

    private static GameObject AddCylinder(Transform parent, string name, Vector3 localPosition, Vector3 localScale, Vector3 localEuler, Material material)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPosition;
        go.transform.localEulerAngles = localEuler;
        go.transform.localScale = localScale;
        RemoveCollider(go);
        go.GetComponent<Renderer>().sharedMaterial = material;
        return go;
    }

    private static void RemoveCollider(GameObject go)
    {
        var collider = go.GetComponent<Collider>();
        if (collider != null) UnityEngine.Object.DestroyImmediate(collider);
    }

    private static int BuildSurfaceOverlays(Scene scene, Transform parent, bool surfaceInterior)
    {
        var sourceRenderers = scene.GetRootGameObjects()
            .Where(g => g.name != "Laboratory Environment Upgrade")
            .SelectMany(g => g.GetComponentsInChildren<Renderer>(true))
            .Where(r => r != null)
            .ToArray();

        var keys = new HashSet<string>();
        int count = 0;
        foreach (var r in sourceRenderers)
        {
            string path = PathOf(r.transform).ToLowerInvariant();
            Bounds b = r.bounds;
            if (path.Contains("floor") && b.size.x > 1f && b.size.z > 1f && b.size.y < 1f)
            {
                string key = BoundsKey("F", b);
                if (keys.Add(key))
                {
                    CreateSurface("Resin floor tile · " + count, parent, MakePlaneMesh("Floor", b.size.x, b.size.z, 1.25f, false, false), floorTile, new Vector3(b.center.x, b.max.y + 0.012f, b.center.z));
                    count++;
                }
            }
            else if (path.Contains("ceiling") && b.size.x > 1f && b.size.z > 1f && b.size.y < 1.5f)
            {
                string key = BoundsKey("C", b);
                if (keys.Add(key))
                {
                    CreateSurface("Ceiling panel · " + count, parent, MakePlaneMesh("Ceiling", b.size.x, b.size.z, 1.6f, true, false), ceilingTile, new Vector3(b.center.x, b.min.y - 0.015f, b.center.z));
                    count++;
                }
            }
            else if (!surfaceInterior && path.Contains("wall 0") && b.size.y > 1.5f && !SkipWall(path))
            {
                bool alongX = b.size.z < 0.8f && b.size.x > 1.2f;
                bool alongZ = b.size.x < 0.8f && b.size.z > 1.2f;
                if (!alongX && !alongZ) continue;
                float length = alongX ? b.size.x : b.size.z;
                string key = BoundsKey("W", b);
                if (!keys.Add(key)) continue;
                var mesh = MakePlaneMesh(alongX ? "WallX" : "WallZ", length, b.size.y - 0.08f, 1.0f, false, true);
                CreateSurface("Ceramic wall tile · " + count, parent, mesh, wallTile, b.center);
                count++;
            }
        }

        if (surfaceInterior)
            count += AddSurfaceInteriorWainscot(parent);
        return count;
    }

    private static bool SkipWall(string path)
    {
        string[] skip = { "cage", "hexagonal", "glass", "door", "jamb", "lintel", "handle", "window", "threshold", "central" };
        return skip.Any(path.Contains);
    }

    private static int AddSurfaceInteriorWainscot(Transform parent)
    {
        int count = 0;
        float y = 0.72f;
        foreach (float z in new[] { -26.02f, 24.98f })
        {
            CreateSurface("Ground lab tiled wall · " + count, parent, MakePlaneMesh("WallX", 38f, 1.35f, 1f, false, true), wallTile, new Vector3(0, y, z));
            count++;
        }
        foreach (float x in new[] { -20.98f, 20.98f })
        {
            CreateSurface("Ground lab tiled wall · " + count, parent, MakePlaneMesh("WallZ", 47f, 1.35f, 1f, false, true), wallTile, new Vector3(x, y, -1f));
            count++;
        }
        return count;
    }

    private static void CreateSurface(string name, Transform parent, Mesh mesh, Material mat, Vector3 position)
    {
        var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
        go.transform.SetParent(parent, true);
        go.transform.position = position;
        go.GetComponent<MeshFilter>().sharedMesh = mesh;
        go.GetComponent<MeshRenderer>().sharedMaterial = mat;
        GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic);
    }

    private static Mesh MakePlaneMesh(string kind, float width, float height, float tileSize, bool reverse, bool doubleSided)
    {
        width = Mathf.Max(0.1f, (float)Math.Round(width, 2));
        height = Mathf.Max(0.1f, (float)Math.Round(height, 2));
        string safe = $"{kind}_{width:F2}_{height:F2}".Replace('.', '_');
        string path = MeshFolder + "/" + safe + ".asset";
        var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (existing != null) return existing;

        var mesh = new Mesh { name = safe };
        bool wallX = kind == "WallX";
        bool wallZ = kind == "WallZ";
        if (wallX)
        {
            mesh.vertices = new[] { new Vector3(-width/2,-height/2,0), new Vector3(width/2,-height/2,0), new Vector3(width/2,height/2,0), new Vector3(-width/2,height/2,0) };
        }
        else if (wallZ)
        {
            mesh.vertices = new[] { new Vector3(0,-height/2,-width/2), new Vector3(0,-height/2,width/2), new Vector3(0,height/2,width/2), new Vector3(0,height/2,-width/2) };
        }
        else
        {
            mesh.vertices = new[] { new Vector3(-width/2,0,-height/2), new Vector3(width/2,0,-height/2), new Vector3(width/2,0,height/2), new Vector3(-width/2,0,height/2) };
        }
        mesh.uv = new[] { Vector2.zero, new Vector2(width/tileSize,0), new Vector2(width/tileSize,height/tileSize), new Vector2(0,height/tileSize) };
        if (doubleSided)
            mesh.triangles = new[] { 0, 1, 2, 0, 2, 3, 2, 1, 0, 3, 2, 0 };
        else if (reverse)
            mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
        else
            mesh.triangles = new[] { 0, 2, 1, 0, 3, 2 };
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        AssetDatabase.CreateAsset(mesh, path);
        return mesh;
    }

    private static int PlaceLights(Scene scene, Transform parent, string scenePath)
    {
        var positions = new List<Vector3>();
        if (scenePath.EndsWith("SoloScene2.unity"))
        {
            foreach (float x in new[] { -14f, -7f, 0f, 7f, 14f })
                foreach (float z in new[] { -19f, -7f, 5f, 17f })
                    positions.Add(new Vector3(x, 4.18f, z));
        }
        else
        {
            foreach (float x in new[] { -12f, 0f, 12f })
                foreach (float z in new[] { -34f, -22f, -10f, 2f })
                    positions.Add(new Vector3(x, 3.98f, z));
            positions.AddRange(new[]
            {
                new Vector3(51f,3.98f,0), new Vector3(64f,3.98f,0), new Vector3(77f,3.98f,0),
                new Vector3(84f,3.98f,-5), new Vector3(84f,3.98f,5), new Vector3(93f,3.98f,0),
                new Vector3(114f,3.98f,0)
            });
        }

        for (int i = 0; i < positions.Count; i++)
        {
            var go = InstantiatePrefab("LED_CeilingPanel", scene, parent, positions[i], i % 2 == 0 ? 0f : 90f);
            go.name = $"LED ceiling panel {i + 1:00}";
            var light = go.GetComponentInChildren<Light>(true);
            if (light != null) light.enabled = i % 2 == 0;
        }
        return positions.Count;
    }

    private static int PlaceProps(Scene scene, Transform parent, string scenePath)
    {
        var p = new List<Placement>();
        if (scenePath.EndsWith("SoloScene2.unity"))
        {
            p.Add(new Placement("WallUtilityCabinet", new Vector3(-20.72f,1.10f,-12), 90));
            p.Add(new Placement("WallUtilityCabinet", new Vector3(20.72f,1.10f,9), -90));
            p.Add(new Placement("EmergencyPowerBox", new Vector3(20.72f,1.25f,-17), -90));
            p.Add(new Placement("CleanroomAirFilter", new Vector3(-10,4.10f,4), 0));
            p.Add(new Placement("CleanroomAirFilter", new Vector3(10,4.10f,4), 0));
            p.Add(new Placement("CeilingCableTray", new Vector3(0,3.86f,-8), 0));
            p.Add(new Placement("LabGasPipeRack", new Vector3(-20.64f,1.0f,12), 90));
            p.Add(new Placement("RollingLabStool", new Vector3(-14,0.02f,15.2f), 15));
            p.Add(new Placement("RollingLabStool", new Vector3(14,0.02f,15.2f), -20));
            p.Add(new Placement("SealedSupplyCrate", new Vector3(17.5f,0.38f,-15), 90));
            p.Add(new Placement("WallSensorCluster", new Vector3(0,1.55f,-25.82f), 0));
            p.Add(new Placement("FloorDrain", new Vector3(0,0.04f,12), 0));
            p.Add(new Placement("ModularLabBench", new Vector3(-8.5f,0.02f,8), 0));
            p.Add(new Placement("ModularLabBench", new Vector3(8.5f,0.02f,8), 180));
            p.Add(new Placement("MobileInstrumentCart", new Vector3(-7.2f,0.02f,11), 25));
            p.Add(new Placement("SampleStorageRack", new Vector3(-19.7f,0.02f,-3), 90));
            p.Add(new Placement("SampleStorageRack", new Vector3(19.7f,0.02f,14), -90));
            p.Add(new Placement("DeconPartition", new Vector3(14.5f,0.02f,-8), 90));
        }
        else
        {
            p.Add(new Placement("WallUtilityCabinet", new Vector3(-17.72f,1.10f,-28), 90));
            p.Add(new Placement("WallUtilityCabinet", new Vector3(17.72f,1.10f,-17), -90));
            p.Add(new Placement("EmergencyPowerBox", new Vector3(17.72f,1.25f,-31), -90));
            p.Add(new Placement("CleanroomAirFilter", new Vector3(-9,3.92f,-23), 0));
            p.Add(new Placement("CleanroomAirFilter", new Vector3(9,3.92f,-23), 0));
            p.Add(new Placement("CeilingCableTray", new Vector3(0,3.75f,-23), 90));
            p.Add(new Placement("LabGasPipeRack", new Vector3(-17.62f,1.0f,-12), 90));
            p.Add(new Placement("RollingLabStool", new Vector3(-10,0.02f,-25), 15));
            p.Add(new Placement("RollingLabStool", new Vector3(10,0.02f,-25), -20));
            p.Add(new Placement("SealedSupplyCrate", new Vector3(14.5f,0.38f,-34), 90));
            p.Add(new Placement("WallSensorCluster", new Vector3(0,1.55f,-38.72f), 0));
            p.Add(new Placement("FloorDrain", new Vector3(0,0.04f,-23), 0));
            p.Add(new Placement("WallUtilityCabinet", new Vector3(77,1.10f,-10.28f), 0));
            p.Add(new Placement("EmergencyPowerBox", new Vector3(91,1.25f,10.28f), 180));
            p.Add(new Placement("CleanroomAirFilter", new Vector3(84,3.92f,0), 0));
            p.Add(new Placement("CeilingCableTray", new Vector3(76,3.75f,0), 0));
            p.Add(new Placement("SealedSupplyCrate", new Vector3(60.5f,0.38f,-7.2f), 0));
            p.Add(new Placement("WallSensorCluster", new Vector3(69,1.55f,-10.28f), 0));
            p.Add(new Placement("FloorDrain", new Vector3(84,0.04f,0), 0));
            p.Add(new Placement("ModularLabBench", new Vector3(-8.5f,0.02f,-20), 0));
            p.Add(new Placement("ModularLabBench", new Vector3(8.5f,0.02f,-20), 180));
            p.Add(new Placement("ModularLabBench", new Vector3(-8.5f,0.02f,-29), 180));
            p.Add(new Placement("MobileInstrumentCart", new Vector3(-7.0f,0.02f,-15), 20));
            p.Add(new Placement("MobileInstrumentCart", new Vector3(7.0f,0.02f,-31), -20));
            p.Add(new Placement("SampleStorageRack", new Vector3(-17.2f,0.02f,-20), 90));
            p.Add(new Placement("SampleStorageRack", new Vector3(17.2f,0.02f,-25), -90));
            p.Add(new Placement("DeconPartition", new Vector3(13.0f,0.02f,-10), 90));
            p.Add(new Placement("ModularLabBench", new Vector3(82.5f,0.02f,-3.5f), 0));
            p.Add(new Placement("ModularLabBench", new Vector3(85.5f,0.02f,3.5f), 180));
            p.Add(new Placement("MobileInstrumentCart", new Vector3(63,0.02f,4.5f), 90));
            p.Add(new Placement("SampleStorageRack", new Vector3(58.2f,0.02f,8.6f), 180));
            p.Add(new Placement("DeconPartition", new Vector3(72,0.02f,0), 90));
        }

        for (int i = 0; i < p.Count; i++)
        {
            var item = p[i];
            var go = InstantiatePrefab(item.prefab, scene, parent, item.position, item.yaw);
            go.name = item.prefab + " · " + (i + 1).ToString("00");
        }
        return p.Count;
    }

    private static GameObject InstantiatePrefab(string name, Scene scene, Transform parent, Vector3 position, float yaw)
    {
        var prefab = prefabs[name];
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
        go.transform.SetParent(parent, true);
        go.transform.position = position;
        go.transform.rotation = Quaternion.Euler(0, yaw, 0);
        return go;
    }

    private static string BoundsKey(string prefix, Bounds b)
    {
        return prefix + ":" + Math.Round(b.center.x, 1) + ":" + Math.Round(b.center.y, 1) + ":" + Math.Round(b.center.z, 1) + ":" + Math.Round(b.size.x, 1) + ":" + Math.Round(b.size.y, 1) + ":" + Math.Round(b.size.z, 1);
    }

    private static string PathOf(Transform t)
    {
        var stack = new Stack<string>();
        while (t != null)
        {
            stack.Push(t.name);
            t = t.parent;
        }
        return string.Join("/", stack);
    }

    private struct Placement
    {
        public readonly string prefab;
        public readonly Vector3 position;
        public readonly float yaw;
        public Placement(string prefab, Vector3 position, float yaw)
        {
            this.prefab = prefab;
            this.position = position;
            this.yaw = yaw;
        }
    }
}
