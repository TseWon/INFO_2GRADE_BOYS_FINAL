using System;
using System.Linq;
using FacilityEscape;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class ExpandMultiChase
{
    static Transform root;
    static Material metal, rust, yellow, lamp;
    static MultiEscapeCampaign c;
    public static string Run()
    {
        if (Application.isPlaying) throw new Exception("Stop Play Mode before editing.");
        var scene = UnityEngine.SceneManagement.SceneManager.GetSceneByPath("Assets/Scene/MultiScene1.unity");
        if (!scene.isLoaded) scene = EditorSceneManager.OpenScene("Assets/Scene/MultiScene1.unity", OpenSceneMode.Additive);
        c = scene.GetRootGameObjects().SelectMany(o => o.GetComponentsInChildren<MultiEscapeCampaign>(true)).Single();
        var hall = c.transform.Find("03_Pursuit");
        if (hall.Find("ExpandedChase") != null) throw new Exception("Expansion already exists; edit in place.");
        Undo.RecordObject(c, "Expand multiplayer chase");
        root = Group("ExpandedChase", hall, Vector3.zero);
        Undo.RegisterCreatedObjectUndo(root.gameObject, "Expand multiplayer chase");
        metal = Mat("BlackSteel"); rust = Mat("OxidizedSteel"); yellow = Mat("WornSafetyPaint"); lamp = Mat("WarmLight");
        Array.Resize(ref c.targets, 17);
        Panel(13, new Vector3(-1.8f,1.4f,26.65f), "A 전용 배전반 / 철문 전원 복구", "A / RESTORE POWER");
        Panel(14, new Vector3(-3.5f,1.4f,38.65f), "B 전용 배전반 / 철문 전원 복구", "B / RESTORE POWER");
        Panel(15, new Vector3(3.6f,1.3f,33.65f), "소음 장치 / 추격 5초 지연 / 1회용", "NOISE LURE / E");
        Panel(16, new Vector3(-3.6f,1.3f,42.5f), "소음 장치 / 추격 5초 지연 / 1회용", "NOISE LURE / E");
        // Two-sided islands create real route choices without narrow deadlock points.
        Cabinet("EntryServiceIsland", new Vector3(0,0,24.3f), new Vector3(1.3f,1.9f,1.8f));
        Cabinet("GeneratorIsland", new Vector3(0,0,46.9f), new Vector3(3.6f,2.6f,2.8f));
        Cabinet("ExitStorageIsland", new Vector3(0,0,58.3f), new Vector3(4.1f,2.5f,2.6f));
        Sign("PowerRouteA", "A POWER  <    |    ROUTE  >", new Vector3(0,2.9f,26.7f), .036f);
        Sign("PowerRouteB", "B POWER  <    |    GATE  >", new Vector3(-.6f,2.9f,38.7f), .036f);
        Sign("SplitRoute", "<  SERVICE     GENERATOR  >", new Vector3(0,2.9f,45.45f), .038f);
        Sign("ExitSplit", "<  EXIT     STORAGE  >", new Vector3(0,2.85f,56.9f), .04f);
        var gateSign = hall.Find("GateInstructions");
        if (gateSign != null)
        {
            Undo.RecordObject(gateSign.GetComponent<TextMesh>(), "Update gate instructions");
            gateSign.GetComponent<TextMesh>().text = "RESTORE A + B POWER\nTHEN HOLD BOTH SWITCHES";
            gateSign.GetComponent<TextMesh>().characterSize = .041f;
        }
        var oldStripes = hall.Cast<Transform>().Where(t => t.name == "EscapeRouteStripe").ToArray();
        foreach (var stripe in oldStripes) { Undo.RecordObject(stripe.gameObject, "Replace route markings"); stripe.gameObject.SetActive(false); }
        Vector3[] points = {
            new Vector3(0,0,9),new Vector3(1.8f,0,12),new Vector3(1.8f,0,18),new Vector3(0,0,21.5f),
            new Vector3(3.7f,0,23),new Vector3(3.7f,0,29),new Vector3(-3.7f,0,31.5f),
            new Vector3(-3.7f,0,36),new Vector3(3.7f,0,37.5f),new Vector3(3.7f,0,41),
            new Vector3(3.3f,0,44.5f),new Vector3(3.3f,0,49),new Vector3(0,0,50.5f),
            new Vector3(0,2.9f,52),new Vector3(0,0,54),new Vector3(-3.4f,0,55.5f),
            new Vector3(-3.4f,0,60.5f),new Vector3(0,0,62.2f)
        };
        var routeRoot = Group("PursuitRoute", root, Vector3.zero);
        c.pursuitRoute = points.Select((p,i) => Group("Route_"+i, routeRoot, p)).ToArray();
        for(int i=4;i<points.Length;i++)
            if(points[i].y==0 && points[i-1].y==0) Stripe(points[i-1],points[i]);
        Stripe(new Vector3(0,0,21.5f),new Vector3(-1.8f,0,23));
        Stripe(new Vector3(-1.8f,0,23),new Vector3(-1.8f,0,25.6f));
        Stripe(new Vector3(-3.7f,0,36),new Vector3(-3.5f,0,37.5f));
        Stripe(new Vector3(0,0,44),new Vector3(-2.7f,0,45));
        Stripe(new Vector3(-2.7f,0,45),new Vector3(-2.7f,0,49));
        Stripe(new Vector3(-2.7f,0,49),new Vector3(0,0,50));
        Stripe(new Vector3(0,0,54),new Vector3(3.4f,0,55.5f));
        Stripe(new Vector3(3.4f,0,55.5f),new Vector3(3.4f,0,60.5f));
        Stripe(new Vector3(3.4f,0,60.5f),new Vector3(0,0,62.2f));
        foreach(Transform prop in hall)
            if((prop.name=="AbandonedCrate"||prop.name=="CrateBand")&&Mathf.Abs(prop.position.z-47)<.1f)
            { Undo.RecordObject(prop,"Widen service aisle"); var p=prop.position;p.x=-4.1f;prop.position=p; }
        EditorUtility.SetDirty(c);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        PrefabUtility.SaveAsPrefabAsset(c.transform.root.gameObject,"Assets/MultiplayerPrototype/Prefabs/FacilityEscapePrototype.prefab");
        AssetDatabase.SaveAssets();
        return "Saved MultiScene1 and prefab: 17 targets, 3 route islands, 2 relays, 2 noise lures, 18 pursuit waypoints.";
    }
    static Material Mat(string name) => AssetDatabase.LoadAssetAtPath<Material>("Assets/MultiplayerCampaign/Materials/"+name+".mat");
    static Transform Group(string name,Transform parent,Vector3 position)
    { var t=new GameObject(name).transform;t.SetParent(parent,false);t.position=position;return t; }
    static Transform Box(string name,Transform parent,Vector3 p,Vector3 size,Material material,bool solid=true)
    {
        var o=GameObject.CreatePrimitive(PrimitiveType.Cube);o.name=name;o.transform.SetParent(parent,false);
        o.transform.position=p;o.transform.localScale=size;o.GetComponent<Renderer>().sharedMaterial=material;
        if(!solid)UnityEngine.Object.DestroyImmediate(o.GetComponent<Collider>());
        return o.transform;
    }
    static TextMesh Sign(string name,string text,Vector3 p,float size)
    {
        var t=Group(name,root,p).gameObject.AddComponent<TextMesh>();t.text=text;t.characterSize=size;t.fontSize=60;
        t.anchor=TextAnchor.MiddleCenter;t.alignment=TextAlignment.Center;t.color=new Color(1,.83f,.48f);
        t.gameObject.AddComponent<MultiEscapeWorldText>();return t;
    }
    static void Panel(int action,Vector3 p,string prompt,string label)
    {
        var t=Group("Target_"+action,root,p);
        Box("ControlPanel",t,p,new Vector3(.9f,.8f,.2f),yellow);
        Box("Switch",t,p+new Vector3(0,0,-.13f),new Vector3(.22f,.32f,.08f),metal,false);
        var target=t.gameObject.AddComponent<MultiEscapeCampaignTarget>();target.action=action;target.prompt=prompt;
        target.display=Sign("DeviceLabel_"+action,label,p+new Vector3(0,.62f,-.13f),.03f);
        c.targets[action]=target;
        var l=Group("DeviceLamp",t,p+new Vector3(0,.9f,-.45f)).gameObject.AddComponent<Light>();
        l.type=LightType.Point;l.color=new Color(1,.73f,.3f);l.intensity=1.4f;l.range=3.5f;
        Box("Indicator",t,p+new Vector3(.3f,.22f,-.12f),new Vector3(.1f,.1f,.04f),lamp,false);
    }
    static void Cabinet(string name,Vector3 p,Vector3 size)
    {
        var t=Group(name,root,p);
        Box("Housing",t,p+Vector3.up*(size.y*.5f),size,metal);
        for(int i=0;i<5;i++)
            Box("Vent",t,p+new Vector3(0,.55f+i*.23f,-size.z*.5f-.012f),new Vector3(size.x*.72f,.06f,.02f),rust,false);
        Box("SafetyTrim",t,p+new Vector3(0,size.y-.2f,-size.z*.5f-.02f),new Vector3(size.x*.94f,.12f,.025f),yellow,false);
        for(int side=-1;side<=1;side+=2)
            Box("CornerPost",t,p+new Vector3(side*(size.x*.5f-.06f),size.y*.5f,-size.z*.5f-.03f),new Vector3(.1f,size.y,.05f),rust,false);
    }
    static void Stripe(Vector3 a,Vector3 b)
    {
        var t=Box("RouteMarking",root,(a+b)*.5f+Vector3.up*.028f,new Vector3(.065f,.012f,Vector3.Distance(a,b)),yellow,false);
        t.rotation=Quaternion.LookRotation(b-a);
    }
}