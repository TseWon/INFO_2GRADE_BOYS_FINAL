using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class BuildLaboratoryPropExpansion
{
    private const string RootFolder = "Assets/Environment/LaboratoryPropExpansion";
    private const string MaterialFolder = RootFolder + "/Materials";
    private const string PrefabFolder = RootFolder + "/Prefabs";

    private static Material dark, metal, red, yellow, blue, rubber, glow, green, white, orange, copper, glass;
    private static readonly Dictionary<string, GameObject> prefabs = new Dictionary<string, GameObject>();

    public static string Run()
    {
        var active = SceneManager.GetActiveScene();
        if (active.isDirty) return "REFUSED: active scene has unsaved changes: " + active.path;
        string restore = active.path;

        EnsureFolder("Assets/Environment", "LaboratoryPropExpansion");
        EnsureFolder(RootFolder, "Materials");
        EnsureFolder(RootFolder, "Prefabs");
        LoadMaterials();
        BuildPrefabs();

        var sb = new StringBuilder();
        string[] scenes = { "Assets/Scene/SoloScene2.unity", "Assets/Scene/SoloScene3.unity", "Assets/Scene/SoloScene4.unity" };
        try
        {
            foreach (string path in scenes)
            {
                var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                var old = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "Laboratory Prop Expansion");
                if (old != null) UnityEngine.Object.DestroyImmediate(old);
                var root = new GameObject("Laboratory Prop Expansion");
                SceneManager.MoveGameObjectToScene(root, scene);
                var placements = path.EndsWith("SoloScene2.unity") ? GroundPlacements() : UndergroundPlacements(path.EndsWith("SoloScene4.unity"));
                for (int i = 0; i < placements.Count; i++)
                {
                    var p = placements[i];
                    var go = (GameObject)PrefabUtility.InstantiatePrefab(prefabs[p.name], scene);
                    go.name = p.name + " · " + (i + 1).ToString("00");
                    go.transform.SetParent(root.transform, true);
                    go.transform.position = p.position;
                    go.transform.rotation = Quaternion.Euler(0, p.yaw, 0);
                }
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                sb.AppendLine(path + ": added " + placements.Count + " expansion props");
            }
        }
        finally
        {
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            if (!string.IsNullOrEmpty(restore)) EditorSceneManager.OpenScene(restore, OpenSceneMode.Single);
        }
        return sb.ToString();
    }

    private static void EnsureFolder(string parent, string child)
    {
        string path = parent + "/" + child;
        if (!AssetDatabase.IsValidFolder(path)) AssetDatabase.CreateFolder(parent, child);
    }

    private static void LoadMaterials()
    {
        dark = Load("M_Lab_DarkMetal");
        metal = Load("M_Lab_LightMetal");
        red = Load("M_Lab_EmergencyRed");
        yellow = Load("M_Lab_HazardYellow");
        blue = Load("M_Lab_GasPipeBlue");
        rubber = Load("M_Lab_Rubber");
        glow = Load("M_Lab_SensorGlow");
        green = Mat("M_Expansion_MedicalGreen", new Color(0.08f, 0.34f, 0.25f), 0.18f, 0.38f);
        white = Mat("M_Expansion_SterileWhite", new Color(0.72f, 0.76f, 0.75f), 0.12f, 0.44f);
        orange = Mat("M_Expansion_UtilityOrange", new Color(0.82f, 0.22f, 0.035f), 0.18f, 0.35f);
        copper = Mat("M_Expansion_Copper", new Color(0.42f, 0.18f, 0.07f), 0.8f, 0.55f);
        glass = Mat("M_Expansion_DarkGlass", new Color(0.03f, 0.11f, 0.14f), 0.25f, 0.86f, new Color(0.02f, 0.28f, 0.34f));
    }

    private static Material Load(string name) => AssetDatabase.LoadAssetAtPath<Material>("Assets/Environment/LaboratoryUpgrade/Materials/" + name + ".mat");

    private static Material Mat(string name, Color color, float metallic, float smooth, Color? emission = null)
    {
        string path = MaterialFolder + "/" + name + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard")) { name = name };
            AssetDatabase.CreateAsset(mat, path);
        }
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
        if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smooth);
        if (emission.HasValue)
        {
            mat.EnableKeyword("_EMISSION");
            if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", emission.Value);
        }
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static void BuildPrefabs()
    {
        Build("SecurityCamera", SecurityCamera);
        Build("FireExtinguisher", FireExtinguisher);
        Build("FirstAidStation", FirstAidStation);
        Build("WallIntercom", WallIntercom);
        Build("EmergencyExitSign", EmergencyExitSign);
        Build("WarningBeacon", WarningBeacon);
        Build("CeilingSprinkler", CeilingSprinkler);
        Build("PipeValveCluster", PipeValveCluster);
        Build("CableJunctionBox", CableJunctionBox);
        Build("WallConduitBundle", WallConduitBundle);
        Build("CeilingPipeBundle", CeilingPipeBundle);
        Build("OxygenCylinderRack", OxygenCylinderRack);
        Build("LiquidNitrogenDewar", LiquidNitrogenDewar);
        Build("VacuumPump", VacuumPump);
        Build("PortableGenerator", PortableGenerator);
        Build("BatteryUPS", BatteryUPS);
        Build("ServerNode", ServerNode);
        Build("MedicalGurney", MedicalGurney);
        Build("AutopsyTable", AutopsyTable);
        Build("InstrumentTrolley", InstrumentTrolley);
        Build("ChemicalShelving", ChemicalShelving);
        Build("LockerBank", LockerBank);
        Build("MetalPallet", MetalPallet);
        Build("StorageDrumStack", StorageDrumStack);
        Build("ToolBoard", ToolBoard);
        Build("CleaningCart", CleaningCart);
        Build("HandSanitizer", HandSanitizer);
        Build("SampleTubeRack", SampleTubeRack);
        Build("ClipboardStack", ClipboardStack);
        Build("WasteBin", WasteBin);
        Build("RadiationDetector", RadiationDetector);
        Build("WallMonitorArray", WallMonitorArray);
    }

    private static void Build(string name, Action<Transform> builder)
    {
        var scene = EditorSceneManager.NewPreviewScene();
        var root = new GameObject(name);
        SceneManager.MoveGameObjectToScene(root, scene);
        builder(root.transform);
        string path = PrefabFolder + "/" + name + ".prefab";
        PrefabUtility.SaveAsPrefabAsset(root, path);
        EditorSceneManager.ClosePreviewScene(scene);
        prefabs[name] = AssetDatabase.LoadAssetAtPath<GameObject>(path);
    }

    private static GameObject Cube(Transform p, string n, Vector3 pos, Vector3 scale, Material m)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Cube); g.name = n; g.transform.SetParent(p, false); g.transform.localPosition = pos; g.transform.localScale = scale; KillCollider(g); g.GetComponent<Renderer>().sharedMaterial = m; return g;
    }
    private static GameObject Cyl(Transform p, string n, Vector3 pos, Vector3 scale, Vector3 rot, Material m)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Cylinder); g.name = n; g.transform.SetParent(p, false); g.transform.localPosition = pos; g.transform.localScale = scale; g.transform.localEulerAngles = rot; KillCollider(g); g.GetComponent<Renderer>().sharedMaterial = m; return g;
    }
    private static GameObject Sphere(Transform p, string n, Vector3 pos, Vector3 scale, Material m)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Sphere); g.name = n; g.transform.SetParent(p, false); g.transform.localPosition = pos; g.transform.localScale = scale; KillCollider(g); g.GetComponent<Renderer>().sharedMaterial = m; return g;
    }
    private static void KillCollider(GameObject g) { var c = g.GetComponent<Collider>(); if (c != null) UnityEngine.Object.DestroyImmediate(c); }

    private static void SecurityCamera(Transform r)
    {
        Cube(r,"Wall bracket",new Vector3(0,0.22f,0.18f),new Vector3(.16f,.5f,.18f),dark);
        Cube(r,"Camera body",new Vector3(0,0,-.12f),new Vector3(.34f,.25f,.62f),white);
        Sphere(r,"Lens",new Vector3(0,0,-.46f),new Vector3(.17f,.17f,.08f),glass);
    }
    private static void FireExtinguisher(Transform r)
    {
        Cyl(r,"Red cylinder",new Vector3(0,.55f,0),new Vector3(.22f,.48f,.22f),Vector3.zero,red);
        Cyl(r,"Valve",new Vector3(0,1.06f,0),new Vector3(.08f,.1f,.08f),Vector3.zero,metal);
        Cube(r,"Handle",new Vector3(.1f,1.13f,0),new Vector3(.25f,.06f,.08f),dark);
        Cube(r,"Label",new Vector3(0,.6f,-.225f),new Vector3(.19f,.24f,.02f),white);
    }
    private static void FirstAidStation(Transform r)
    {
        Cube(r,"Cabinet",Vector3.zero,new Vector3(.72f,.86f,.24f),white);
        Cube(r,"Green cross vertical",new Vector3(0,0,-.135f),new Vector3(.13f,.44f,.035f),green);
        Cube(r,"Green cross horizontal",new Vector3(0,0,-.137f),new Vector3(.44f,.13f,.035f),green);
    }
    private static void WallIntercom(Transform r)
    {
        Cube(r,"Intercom body",Vector3.zero,new Vector3(.42f,.62f,.16f),dark);
        for(int i=0;i<4;i++) Cube(r,"Speaker slot "+i,new Vector3(0,.18f-i*.09f,-.09f),new Vector3(.25f,.025f,.02f),metal);
        Sphere(r,"Call button",new Vector3(0,-.2f,-.11f),new Vector3(.1f,.1f,.04f),glow);
    }
    private static void EmergencyExitSign(Transform r)
    {
        Cube(r,"Sign housing",Vector3.zero,new Vector3(1.25f,.42f,.10f),dark);
        Cube(r,"Exit luminous face",new Vector3(0,0,-.06f),new Vector3(1.12f,.31f,.025f),glow);
        Cube(r,"Arrow",new Vector3(.34f,0,-.085f),new Vector3(.28f,.07f,.02f),white);
    }
    private static void WarningBeacon(Transform r)
    {
        Cyl(r,"Beacon base",new Vector3(0,.08f,0),new Vector3(.28f,.08f,.28f),Vector3.zero,dark);
        Cyl(r,"Amber dome",new Vector3(0,.30f,0),new Vector3(.22f,.18f,.22f),Vector3.zero,orange);
        Sphere(r,"Glow core",new Vector3(0,.31f,0),new Vector3(.13f,.16f,.13f),yellow);
    }
    private static void CeilingSprinkler(Transform r)
    {
        Cyl(r,"Pipe neck",Vector3.zero,new Vector3(.06f,.18f,.06f),Vector3.zero,copper);
        Cyl(r,"Deflector",new Vector3(0,-.22f,0),new Vector3(.18f,.025f,.18f),Vector3.zero,metal);
        Sphere(r,"Glass bulb",new Vector3(0,-.13f,0),new Vector3(.06f,.1f,.06f),red);
    }
    private static void PipeValveCluster(Transform r)
    {
        for(int i=0;i<3;i++)
        {
            Cyl(r,"Pipe "+i,new Vector3(-.45f+i*.45f,0,0),new Vector3(.11f,.82f,.11f),Vector3.zero,i==0?blue:(i==1?yellow:red));
            Cyl(r,"Valve wheel "+i,new Vector3(-.45f+i*.45f,.25f,-.18f),new Vector3(.2f,.035f,.2f),new Vector3(90,0,0),dark);
        }
        Cube(r,"Mount rail",new Vector3(0,-.72f,.08f),new Vector3(1.35f,.12f,.18f),metal);
    }
    private static void CableJunctionBox(Transform r)
    {
        Cube(r,"Box",Vector3.zero,new Vector3(.58f,.72f,.22f),dark);
        Cube(r,"Cover",new Vector3(0,0,-.13f),new Vector3(.48f,.62f,.035f),metal);
        for(int i=0;i<3;i++) Cyl(r,"Cable gland "+i,new Vector3(-.18f+i*.18f,-.42f,0),new Vector3(.05f,.1f,.05f),Vector3.zero,rubber);
    }
    private static void WallConduitBundle(Transform r)
    {
        for(int i=0;i<4;i++) Cyl(r,"Conduit "+i,new Vector3(-.24f+i*.16f,0,0),new Vector3(.045f,1.1f,.045f),Vector3.zero,i==3?copper:metal);
        Cube(r,"Top clamp",new Vector3(0,.72f,0),new Vector3(.72f,.08f,.14f),dark);
        Cube(r,"Bottom clamp",new Vector3(0,-.72f,0),new Vector3(.72f,.08f,.14f),dark);
    }
    private static void CeilingPipeBundle(Transform r)
    {
        for(int i=0;i<5;i++) Cyl(r,"Ceiling pipe "+i,new Vector3(-.36f+i*.18f,0,0),new Vector3(.06f,1.8f,.06f),new Vector3(90,0,0),i==0?blue:(i==4?red:metal));
        Cube(r,"Hanger A",new Vector3(0,.16f,-1.1f),new Vector3(1.0f,.08f,.08f),dark);
        Cube(r,"Hanger B",new Vector3(0,.16f,1.1f),new Vector3(1.0f,.08f,.08f),dark);
    }
    private static void OxygenCylinderRack(Transform r)
    {
        Cube(r,"Rack",new Vector3(0,.75f,.18f),new Vector3(1.5f,1.5f,.12f),dark);
        for(int i=0;i<4;i++) { Cyl(r,"Oxygen cylinder "+i,new Vector3(-.54f+i*.36f,.58f,0),new Vector3(.15f,.55f,.15f),Vector3.zero,blue); Cyl(r,"Valve "+i,new Vector3(-.54f+i*.36f,1.17f,0),new Vector3(.05f,.08f,.05f),Vector3.zero,metal); }
    }
    private static void LiquidNitrogenDewar(Transform r)
    {
        Cyl(r,"Vacuum vessel",new Vector3(0,.75f,0),new Vector3(.48f,.72f,.48f),Vector3.zero,white);
        Cyl(r,"Black lid",new Vector3(0,1.5f,0),new Vector3(.42f,.12f,.42f),Vector3.zero,dark);
        Cube(r,"Handle",new Vector3(0,1.7f,0),new Vector3(.65f,.08f,.1f),dark);
        Sphere(r,"Cold warning",new Vector3(0,.8f,-.49f),new Vector3(.13f,.13f,.03f),blue);
    }
    private static void VacuumPump(Transform r)
    {
        Cube(r,"Pump base",new Vector3(0,.18f,0),new Vector3(1.1f,.3f,.7f),dark);
        Cyl(r,"Pump motor",new Vector3(-.2f,.55f,0),new Vector3(.3f,.48f,.3f),new Vector3(0,0,90),metal);
        Cyl(r,"Oil chamber",new Vector3(.35f,.55f,0),new Vector3(.26f,.38f,.26f),Vector3.zero,green);
        Cyl(r,"Vacuum port",new Vector3(.35f,1.0f,0),new Vector3(.09f,.13f,.09f),Vector3.zero,copper);
    }
    private static void PortableGenerator(Transform r)
    {
        Cube(r,"Frame base",new Vector3(0,.18f,0),new Vector3(1.8f,.12f,1.0f),dark);
        Cube(r,"Generator body",new Vector3(0,.72f,0),new Vector3(1.45f,.9f,.78f),orange);
        Cube(r,"Control panel",new Vector3(0,.78f,-.42f),new Vector3(.7f,.45f,.05f),dark);
        Sphere(r,"Status",new Vector3(.2f,.85f,-.46f),new Vector3(.08f,.08f,.03f),glow);
        for(int x=-1;x<=1;x+=2) for(int z=-1;z<=1;z+=2) Cyl(r,"Wheel",new Vector3(x*.72f,.12f,z*.42f),new Vector3(.14f,.08f,.14f),new Vector3(90,0,0),rubber);
    }
    private static void BatteryUPS(Transform r)
    {
        Cube(r,"UPS tower",new Vector3(0,.65f,0),new Vector3(.72f,1.3f,.62f),dark);
        Cube(r,"Vent",new Vector3(0,.45f,-.33f),new Vector3(.48f,.38f,.03f),metal);
        Cube(r,"Display",new Vector3(0,.95f,-.34f),new Vector3(.38f,.18f,.03f),glow);
    }
    private static void ServerNode(Transform r)
    {
        Cube(r,"Server cabinet",new Vector3(0,1.1f,0),new Vector3(.9f,2.2f,.85f),dark);
        for(int i=0;i<7;i++) { Cube(r,"Blade "+i,new Vector3(0,.34f+i*.25f,-.44f),new Vector3(.72f,.16f,.035f),metal); Sphere(r,"LED "+i,new Vector3(.25f,.34f+i*.25f,-.47f),new Vector3(.035f,.035f,.02f),i%2==0?glow:yellow); }
    }
    private static void MedicalGurney(Transform r)
    {
        Cube(r,"Mattress",new Vector3(0,.9f,0),new Vector3(2.15f,.18f,.78f),white);
        Cube(r,"Bed frame",new Vector3(0,.72f,0),new Vector3(2.25f,.12f,.88f),metal);
        for(int x=-1;x<=1;x+=2) for(int z=-1;z<=1;z+=2) { Cube(r,"Leg",new Vector3(x*.88f,.4f,z*.33f),new Vector3(.08f,.62f,.08f),dark); Sphere(r,"Caster",new Vector3(x*.88f,.08f,z*.33f),new Vector3(.12f,.12f,.08f),rubber); }
    }
    private static void AutopsyTable(Transform r)
    {
        Cube(r,"Steel table",new Vector3(0,.92f,0),new Vector3(2.4f,.16f,.95f),metal);
        Cube(r,"Center drain slope",new Vector3(0,1.02f,0),new Vector3(1.9f,.05f,.62f),white);
        Cube(r,"Pedestal",new Vector3(0,.45f,0),new Vector3(.75f,.85f,.65f),dark);
        Cyl(r,"Drain",new Vector3(.72f,1.08f,0),new Vector3(.09f,.025f,.09f),Vector3.zero,dark);
    }
    private static void InstrumentTrolley(Transform r)
    {
        for(int i=0;i<3;i++) Cube(r,"Shelf "+i,new Vector3(0,.32f+i*.45f,0),new Vector3(1.1f,.07f,.62f),metal);
        for(int x=-1;x<=1;x+=2) for(int z=-1;z<=1;z+=2) { Cube(r,"Post",new Vector3(x*.48f,.75f,z*.25f),new Vector3(.05f,1.2f,.05f),dark); Sphere(r,"Caster",new Vector3(x*.48f,.08f,z*.25f),new Vector3(.1f,.1f,.07f),rubber); }
        Cube(r,"Tray",new Vector3(0,1.32f,0),new Vector3(.9f,.08f,.48f),white);
    }
    private static void ChemicalShelving(Transform r)
    {
        Cube(r,"Left frame",new Vector3(-.9f,1.1f,0),new Vector3(.1f,2.2f,.7f),dark); Cube(r,"Right frame",new Vector3(.9f,1.1f,0),new Vector3(.1f,2.2f,.7f),dark);
        for(int row=0;row<4;row++) { float y=.25f+row*.58f; Cube(r,"Shelf "+row,new Vector3(0,y,0),new Vector3(1.9f,.07f,.72f),metal); for(int c=0;c<5;c++) Cyl(r,$"Bottle {row}-{c}",new Vector3(-.65f+c*.33f,y+.18f,0),new Vector3(.09f,.16f,.09f),Vector3.zero,(row+c)%3==0?yellow:((row+c)%3==1?blue:red)); }
    }
    private static void LockerBank(Transform r)
    {
        for(int i=0;i<3;i++) { Cube(r,"Locker "+i,new Vector3(-.72f+i*.72f,1.05f,0),new Vector3(.66f,2.1f,.55f),metal); Cube(r,"Vent "+i,new Vector3(-.72f+i*.72f,1.62f,-.29f),new Vector3(.32f,.18f,.03f),dark); Sphere(r,"Handle "+i,new Vector3(-.54f+i*.72f,1.05f,-.32f),new Vector3(.05f,.11f,.03f),dark); }
    }
    private static void MetalPallet(Transform r)
    {
        for(int i=-2;i<=2;i++) Cube(r,"Deck slat "+i,new Vector3(i*.32f,.18f,0),new Vector3(.24f,.10f,1.25f),metal);
        Cube(r,"Left skid",new Vector3(-.62f,.06f,0),new Vector3(.18f,.12f,1.35f),dark); Cube(r,"Right skid",new Vector3(.62f,.06f,0),new Vector3(.18f,.12f,1.35f),dark);
    }
    private static void StorageDrumStack(Transform r)
    {
        Cyl(r,"Drum A",new Vector3(-.4f,.58f,0),new Vector3(.35f,.55f,.35f),Vector3.zero,blue); Cyl(r,"Drum B",new Vector3(.4f,.58f,0),new Vector3(.35f,.55f,.35f),Vector3.zero,orange); Cyl(r,"Drum C",new Vector3(0,1.65f,0),new Vector3(.35f,.55f,.35f),Vector3.zero,metal);
        foreach(float y in new[]{.12f,1.02f}) { Cyl(r,"Band A "+y,new Vector3(-.4f,y,0),new Vector3(.37f,.035f,.37f),Vector3.zero,dark); Cyl(r,"Band B "+y,new Vector3(.4f,y,0),new Vector3(.37f,.035f,.37f),Vector3.zero,dark); }
    }
    private static void ToolBoard(Transform r)
    {
        Cube(r,"Pegboard",Vector3.zero,new Vector3(1.8f,1.1f,.10f),dark);
        for(int i=0;i<5;i++) { Cube(r,"Tool "+i,new Vector3(-.62f+i*.31f,.15f-(i%2)*.28f,-.08f),new Vector3(.08f,.46f,.04f),i%2==0?metal:yellow); }
        Cube(r,"Lower rail",new Vector3(0,-.48f,-.08f),new Vector3(1.55f,.08f,.06f),metal);
    }
    private static void CleaningCart(Transform r)
    {
        Cube(r,"Cart bin",new Vector3(0,.55f,0),new Vector3(1.15f,.75f,.7f),yellow); Cube(r,"Handle",new Vector3(.68f,1.05f,0),new Vector3(.08f,.9f,.7f),dark);
        Sphere(r,"Wheel L",new Vector3(-.38f,.12f,-.34f),new Vector3(.16f,.16f,.09f),rubber); Sphere(r,"Wheel R",new Vector3(.38f,.12f,-.34f),new Vector3(.16f,.16f,.09f),rubber);
        Cyl(r,"Mop bucket",new Vector3(-.25f,1.0f,0),new Vector3(.25f,.25f,.25f),Vector3.zero,blue);
    }
    private static void HandSanitizer(Transform r)
    {
        Cube(r,"Dispenser",Vector3.zero,new Vector3(.28f,.48f,.18f),white); Cube(r,"Window",new Vector3(0,.06f,-.105f),new Vector3(.13f,.18f,.02f),glass); Cube(r,"Lever",new Vector3(0,-.18f,-.14f),new Vector3(.18f,.05f,.14f),dark);
    }
    private static void SampleTubeRack(Transform r)
    {
        Cube(r,"Rack base",new Vector3(0,.08f,0),new Vector3(.9f,.12f,.56f),dark); Cube(r,"Rack top",new Vector3(0,.32f,0),new Vector3(.9f,.07f,.56f),metal);
        for(int x=0;x<5;x++) for(int z=0;z<3;z++) Cyl(r,$"Tube {x}-{z}",new Vector3(-.32f+x*.16f,.42f,-.16f+z*.16f),new Vector3(.035f,.18f,.035f),Vector3.zero,(x+z)%3==0?red:((x+z)%3==1?blue:glow));
    }
    private static void ClipboardStack(Transform r)
    {
        for(int i=0;i<4;i++) { var g=Cube(r,"Clipboard "+i,new Vector3(i*.025f,.025f+i*.045f,0),new Vector3(.42f,.04f,.62f),i%2==0?yellow:white); g.transform.localEulerAngles=new Vector3(0,i*4,0); }
        Cube(r,"Metal clip",new Vector3(.03f,.22f,-.22f),new Vector3(.17f,.035f,.11f),metal);
    }
    private static void WasteBin(Transform r)
    {
        Cyl(r,"Bin body",new Vector3(0,.45f,0),new Vector3(.42f,.45f,.42f),Vector3.zero,dark); Cyl(r,"Red lid",new Vector3(0,.93f,0),new Vector3(.45f,.08f,.45f),Vector3.zero,red); Cube(r,"Bio label",new Vector3(0,.5f,-.43f),new Vector3(.25f,.25f,.025f),yellow);
    }
    private static void RadiationDetector(Transform r)
    {
        Cube(r,"Detector body",new Vector3(0,.55f,0),new Vector3(.38f,.75f,.22f),yellow); Cube(r,"Display",new Vector3(0,.67f,-.13f),new Vector3(.25f,.18f,.025f),glow); Cyl(r,"Probe",new Vector3(.28f,.52f,0),new Vector3(.06f,.38f,.06f),Vector3.zero,dark); Cube(r,"Stand",new Vector3(0,.1f,0),new Vector3(.62f,.08f,.42f),dark);
    }
    private static void WallMonitorArray(Transform r)
    {
        Cube(r,"Monitor frame",Vector3.zero,new Vector3(2.35f,1.25f,.16f),dark);
        for(int x=0;x<3;x++) for(int y=0;y<2;y++) Cube(r,$"Screen {x}-{y}",new Vector3(-.75f+x*.75f,.32f-y*.64f,-.105f),new Vector3(.66f,.52f,.025f),(x+y)%2==0?glass:glow);
    }

    private static List<Placement> GroundPlacements()
    {
        var p = new List<Placement>();
        string[] west = { "FirstAidStation","WallIntercom","CableJunctionBox","WallConduitBundle","FireExtinguisher","ToolBoard","HandSanitizer" };
        string[] east = { "SecurityCamera","EmergencyExitSign","RadiationDetector","WallMonitorArray","FirstAidStation","WallIntercom","FireExtinguisher" };
        for(int i=0;i<west.Length;i++) { p.Add(P(west[i],-20.65f,1.35f,-20+i*6.1f,90)); p.Add(P(east[i],20.65f,1.35f,-20+i*6.1f,-90)); }
        for(int i=0;i<6;i++) p.Add(P("CeilingSprinkler",-12+i*4.8f,4.02f,-12+(i%2)*12,0));
        p.AddRange(new[] {
            P("OxygenCylinderRack",-18.2f,.02f,-18,90), P("LiquidNitrogenDewar",18,.02f,-18,-90),
            P("VacuumPump",-17,.02f,-8,30), P("PortableGenerator",17,.02f,-8,-25),
            P("BatteryUPS",-18,.02f,3,90), P("ServerNode",18,.02f,3,-90),
            P("MedicalGurney",-15,.02f,16,15), P("AutopsyTable",15,.02f,16,-15),
            P("InstrumentTrolley",-11,.02f,20,0), P("ChemicalShelving",19,.02f,20,-90),
            P("LockerBank",-18.5f,.02f,20,90), P("MetalPallet",11,.02f,-18,0),
            P("StorageDrumStack",-11,.02f,-18,0), P("CleaningCart",18,.02f,10,-90),
            P("WasteBin",-18,.02f,10,0), P("RadiationDetector",12,.02f,-12,0),
            P("SampleTubeRack",-8,.96f,8,0), P("ClipboardStack",8,.98f,8,0),
            P("PipeValveCluster",-19.8f,1.1f,-1,90), P("WallConduitBundle",19.8f,1.2f,-2,-90),
            P("CeilingPipeBundle",-9,3.78f,-17,0), P("CeilingPipeBundle",9,3.78f,17,0),
            P("WarningBeacon",-16,.02f,-23,0), P("WarningBeacon",16,.02f,-23,0)
        });
        return p;
    }

    private static List<Placement> UndergroundPlacements(bool scene4)
    {
        var p = new List<Placement>();
        string[] west = { "FirstAidStation","WallIntercom","CableJunctionBox","ToolBoard","FireExtinguisher","HandSanitizer","SecurityCamera" };
        string[] east = { "RadiationDetector","WallMonitorArray","FirstAidStation","WallIntercom","CableJunctionBox","FireExtinguisher","SecurityCamera" };
        for(int i=0;i<west.Length;i++) { float z=-35+i*5.2f; p.Add(P(west[i],-17.55f,1.35f,z,90)); p.Add(P(east[i],17.55f,1.35f,z,-90)); }
        for(int i=0;i<8;i++) p.Add(P("CeilingSprinkler",-12+(i%4)*8,3.86f,-32+(i/4)*20,0));
        p.AddRange(new[] {
            P("OxygenCylinderRack",-15,.02f,-33,90), P("LiquidNitrogenDewar",15,.02f,-33,-90),
            P("VacuumPump",-14,.02f,-25,20), P("PortableGenerator",14,.02f,-25,-20),
            P("BatteryUPS",-15,.02f,-15,90), P("ServerNode",15,.02f,-15,-90),
            P("MedicalGurney",-12,.02f,-10,10), P("AutopsyTable",12,.02f,-10,-10),
            P("InstrumentTrolley",-12,.02f,-30,0), P("ChemicalShelving",16.8f,.02f,-30,-90),
            P("LockerBank",-16.8f,.02f,-20,90), P("MetalPallet",11,.02f,-35,0),
            P("StorageDrumStack",-11,.02f,-35,0), P("CleaningCart",16,.02f,-7,-90),
            P("WasteBin",-16,.02f,-7,0), P("CeilingPipeBundle",-9,3.7f,-28,0),
            P("CeilingPipeBundle",9,3.7f,-18,0), P("PipeValveCluster",-17.2f,1.1f,-4,90),
            P("WarningBeacon",-15,.02f,5,0), P("WarningBeacon",15,.02f,5,0),

            P("FirstAidStation",56,1.35f,-10.1f,0), P("WallIntercom",62,1.35f,-10.1f,0),
            P("SecurityCamera",70,2.9f,-10.1f,0), P("EmergencyExitSign",77,2.9f,-10.1f,0),
            P("CableJunctionBox",88,1.35f,-10.1f,0), P("FireExtinguisher",94,1.0f,-10.1f,0),
            P("WallMonitorArray",84,1.8f,10.1f,180), P("RadiationDetector",91,.02f,7.8f,180),
            P("OxygenCylinderRack",58,.02f,7.6f,180), P("LiquidNitrogenDewar",62,.02f,7.2f,0),
            P("VacuumPump",67,.02f,6.8f,0), P("InstrumentTrolley",72,.02f,7,180),
            P("ChemicalShelving",76,.02f,9.5f,180), P("LockerBank",92,.02f,9.5f,180),
            P("MedicalGurney",80,.02f,-6.5f,0), P("AutopsyTable",88,.02f,-6.5f,180),
            P("PortableGenerator",57,.02f,-7.5f,0), P("BatteryUPS",64,.02f,-7.8f,0),
            P("ServerNode",94,.02f,-7.8f,180), P("MetalPallet",69,.02f,-7.5f,0),
            P("StorageDrumStack",74,.02f,-7.5f,0), P("CleaningCart",90,.02f,6.5f,180),
            P("WasteBin",86,.02f,6.7f,0), P("CeilingPipeBundle",61,3.7f,0,90),
            P("CeilingPipeBundle",88,3.7f,0,90), P("CeilingSprinkler",70,3.86f,0,0),
            P("CeilingSprinkler",90,3.86f,0,0), P("PipeValveCluster",95,1.1f,9.8f,180),
            P("ToolBoard",58,1.5f,-9.9f,0), P("HandSanitizer",82,1.4f,-9.9f,0),
            P("SampleTubeRack",82,.98f,-3.4f,0), P("ClipboardStack",86,.98f,3.4f,0)
        });
        if(scene4)
        {
            p.Add(P("RadiationDetector",96,.02f,5.5f,180));
            p.Add(P("WarningBeacon",96,.02f,-5.5f,0));
            p.Add(P("WallConduitBundle",95.5f,1.25f,-9.8f,0));
        }
        return p;
    }

    private static Placement P(string name, float x, float y, float z, float yaw) => new Placement(name, new Vector3(x,y,z), yaw);
    private struct Placement
    {
        public string name; public Vector3 position; public float yaw;
        public Placement(string n, Vector3 p, float y) { name=n; position=p; yaw=y; }
    }
}
