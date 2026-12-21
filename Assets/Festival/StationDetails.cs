using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;

namespace HollowCreek
{
    static class StationDetails
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Init()
        {
            SceneManager.sceneLoaded -= Dress;
            SceneManager.sceneLoaded += Dress;
        }

        static void WeatherExterior(Scene scene,GameObject owner)
        {
            var damage=Resources.Load<GameObject>("D9/StationDamage");
            var shader=Resources.Load<Shader>("D9/WeatheredStation");
            if(!damage || !shader || !shader.isSupported)return;
            var parts=damage.GetComponentsInChildren<MeshFilter>(true);
            var finishes=new System.Collections.Generic.Dictionary<Material,Material>();
            foreach(var root in scene.GetRootGameObjects())
            {
                bool iron=root.name=="Hollow Creek Iron Perimeter";
                if(!iron && root.name!="Surface Research Station - Snow Site")continue;
                foreach(var r in root.GetComponentsInChildren<MeshRenderer>(true))
                {
                    if(!iron && r.TryGetComponent<MeshFilter>(out var target))
                    foreach(var part in parts)
                        if(r.name==part.name || r.name=="LOD1_"+part.name)
                            target.sharedMesh=part.sharedMesh;
                    var original=r.sharedMaterial;
                    if(!original)continue;
                    if(iron){
                        if(!original.name.StartsWith("IP_") || original.name=="IP_Concrete")continue;
                    }else if(original.name!="SR_IvoryPaint" && original.name!="SR_RoofAlloy" &&
                             original.name!="SR_Graphite" && original.name!="SR_SmokedGlazing")continue;
                    if(!finishes.TryGetValue(original,out var aged)){
                        aged=new Material(original){shader=shader};
                        aged.SetFloat("_Iron",iron?1:0);
                        aged.SetFloat("_Glass",original.name=="SR_SmokedGlazing"?1:0);
                        finishes.Add(original,aged);
                        owner.AddComponent<PropMaterialLifetime>().owned=aged;
                    }
                    r.sharedMaterial=aged;
                }
            }
        }

        static void Dress(Scene scene, LoadSceneMode mode)
        {
            if (!scene.path.StartsWith("Assets/Scene/SoloScene") || scene.name.Length!=10 || scene.name[9]<'1' || scene.name[9]>'5') return;
            var steel = new Color(.22f,.32f,.31f);
            var ivory = new Color(.76f,.72f,.58f);
            var oxide = new Color(.57f,.19f,.09f);
            var material = Resources.Load<Material>("D9/Sleeve");
            var cube = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            var group = new GameObject("Station | Architectural details");
            SceneManager.MoveGameObjectToScene(group,scene);
            void Part(Vector3 p, Vector3 scale, Color color, float yaw=0)
            {
                var g = new GameObject("Trim",typeof(MeshFilter),typeof(MeshRenderer));
                g.transform.SetParent(group.transform,false);
                g.transform.SetPositionAndRotation(p,Quaternion.Euler(0,yaw,0));
                g.transform.localScale=scale;
                g.GetComponent<MeshFilter>().sharedMesh=cube;
                var r=g.GetComponent<MeshRenderer>();
                r.sharedMaterial=material;
                r.shadowCastingMode=ShadowCastingMode.Off;
                var props=new MaterialPropertyBlock();
                props.SetColor("_Color",color);
                r.SetPropertyBlock(props);
            }
            if(scene.name=="SoloScene1"){
                WeatherExterior(scene,group);
                var trail=Resources.Load<Mesh>("D9/DriftTrail");
                if(trail)
                foreach(var root in scene.GetRootGameObjects())
                {
                    var floor=root.transform.Find("Snow-covered ground 400 x 400 m");
                    if(floor && floor.TryGetComponent<MeshFilter>(out var filter))
                        filter.sharedMesh=trail;
                }
                var snow=Resources.Load<GameObject>("D9/ForecourtSnow");
                var shader=Resources.Load<Shader>("D9/SnowRelief");
                if(snow && shader){
                    var marks=Object.Instantiate(snow,group.transform,false);
                    var finish=new Material(shader);
                    marks.AddComponent<PropMaterialLifetime>().owned=finish;
                    foreach(var surface in marks.GetComponentsInChildren<MeshRenderer>()){
                        surface.sharedMaterial=finish;
                        surface.shadowCastingMode=ShadowCastingMode.Off;
                    }
                }
                foreach (var root in scene.GetRootGameObjects())
                foreach (var target in root.GetComponentsInChildren<HollowCreekTarget>())
                {
                    if (target.interaction != Interaction.Profile) continue;
                    var p = target.transform.position;
                    Part(p + Vector3.down*.76f, new Vector3(.9f,.87f,.65f), steel);
                    Part(p + Vector3.down*.29f, new Vector3(.98f,.07f,.7f), ivory);
                    Part(p + new Vector3(0,-.14f,.09f), new Vector3(.33f,.26f,.12f), steel);
                    Part(p + new Vector3(0,-.35f,-.33f), new Vector3(.76f,.05f,.02f), oxide);
                    var lamp = new GameObject("Orders reading light").AddComponent<Light>();
                    lamp.transform.SetParent(group.transform,false);
                    lamp.transform.position = p + new Vector3(0,.32f,-.44f);
                    lamp.type = LightType.Point;
                    lamp.color = new Color(1,.81f,.53f);
                    lamp.range = 1.65f;
                    lamp.intensity = .75f;
                }
                // Gate gantry above the moving leaves and a weather hood over the reader.
                Part(new Vector3(0,4.35f,-80),new Vector3(11,.32f,1.3f),steel);
                Part(new Vector3(0,4.55f,-80),new Vector3(11.2f,.1f,1.46f),Color.white);
                for(int i=-1;i<=1;i+=2){
                    Part(new Vector3(i*5.24f,2.1f,-80),new Vector3(.23f,4.2f,.36f),steel);
                    Part(new Vector3(i*5.24f,1.28f,-80.19f),new Vector3(.24f,.43f,.04f),ivory);
                }
                Part(new Vector3(1.5f,2.95f,-61.45f),new Vector3(1.55f,.11f,1.1f),steel);
            }
            if(scene.name=="SoloScene2"){
                var warning=new GameObject("Containment beacon").AddComponent<Light>();
                warning.transform.SetParent(group.transform,false);
                warning.transform.position=new Vector3(0,2.7f,9.2f);
                warning.color=new Color(1,.13f,.045f);
                warning.range=5.5f;
                warning.intensity=.95f;
                warning.shadows=LightShadows.None;
                foreach(int side in new[]{-1,1}){
                    // Paired floor chevrons lead down both corridors toward the lift.
                    for(int j=0;j<4;j++){
                        var p=new Vector3(side*14,.024f,11-j*4.4f);
                        foreach(int wing in new[]{-1,1})
                            Part(p+Vector3.right*(wing*.17f),new Vector3(.09f,.005f,.49f),ivory,wing*45);
                    }
                }
                Part(new Vector3(0,4.00f,-18.8f),new Vector3(3.3f,.16f,.33f),steel);
                Part(new Vector3(0,3.93f,-18.8f),new Vector3(2,.08f,.3f),ivory);
            }
            if(scene.name=="SoloScene3"){
                foreach(var root in scene.GetRootGameObjects())
                foreach(var sign in root.GetComponentsInChildren<TextMesh>(true)){
                    if(!sign.text.Contains("B2 / CONTAINMENT"))continue;
                    sign.color=ivory;
                    sign.characterSize*=.8f;
                    var b=sign.GetComponent<Renderer>().bounds;
                    Part(b.center+sign.transform.forward*.025f,b.size+new Vector3(.14f,.10f,.018f),new Color(.035f,.045f,.05f));
                }
            }
            if(scene.name=="SoloScene4"){
                // Parent desk details to the corresponding route and preserve the document hit area.
                foreach(var root in scene.GetRootGameObjects())
                foreach(var desk in root.GetComponentsInChildren<Transform>(true)){
                    if(desk.name!="Research desk" || !desk.TryGetComponent<Renderer>(out var surface))continue;
                    var b=surface.bounds;
                    float side=b.center.x>0?-1:1;
                    var edge=new Vector3(b.center.x+side*.67f,b.max.y,b.center.z);
                    int start=group.transform.childCount;
                    Part(edge+Vector3.up*.021f,new Vector3(.32f,.042f,.43f),oxide,side*8);
                    Part(edge+Vector3.up*.046f,new Vector3(.29f,.008f,.38f),ivory,side*14);
                    Part(edge+new Vector3(.045f,.053f,0),new Vector3(.012f,.008f,.21f),steel,side*23);
                    while(group.transform.childCount>start)group.transform.GetChild(start).SetParent(desk,true);
                }
                Part(new Vector3(83,3.15f,4.6f),new Vector3(.095f,1.82f,.095f),steel);
                Part(new Vector3(83,3.95f,4.6f),new Vector3(.48f,.10f,.48f),steel);
                // Ceiling service runs above the two banks of archive desks.
                foreach(int side in new[]{-1,1}){
                    Part(new Vector3(side*5,3.55f,-23),new Vector3(.28f,.18f,31),steel);
                    for(int i=0;i<6;i++)Part(new Vector3(side*5,3.55f,-10-i*5),new Vector3(.32f,.22f,.09f),oxide);
                }
            }
            if(scene.name=="SoloScene5"){
                // Low painted chevrons follow the two existing duct legs.
                var ochre=new Color(1f,.62f,.09f);
                void Chevron(Vector3 center,float heading){
                    foreach(int wing in new[]{-1,1}){
                        Vector3 offset=Quaternion.Euler(0,heading,0)*Vector3.right*(wing*.19f);
                        Part(center+offset,new Vector3(.095f,.008f,.54f),ochre,heading-wing*45);
                    }
                }
                foreach(float z in new[]{68f,77f,86f,94f}) Chevron(new Vector3(12,.012f,z),0);
                foreach(float x in new[]{12f,16f,24f,32f}) Chevron(new Vector3(x,.012f,100),90);
                // Mark the turn at eye level, visible even with an empty battery.
                foreach(int side in new[]{-1,1}){
                    Part(new Vector3(12+side*.73f,.68f,101.025f),new Vector3(.095f,.94f,.025f),ochre);
                    Part(new Vector3(12+side*.73f,.68f,101.005f),new Vector3(.1f,.11f,.012f),steel);
                }
                var turn=new GameObject("Air return turn light").AddComponent<Light>();
                turn.transform.SetParent(group.transform,false);
                turn.transform.position=new Vector3(12.7f,1.22f,100);
                turn.range=3.6f;turn.intensity=.68f;turn.shadows=LightShadows.None;
                turn.color=new Color(1,.68f,.3f);

                for(int i=-1;i<=1;i+=2){
                    Part(new Vector3(i*2.84f,1.08f,25),new Vector3(.05f,.14f,75),oxide);
                    Part(new Vector3(i*2.72f,3.21f,25),new Vector3(.24f,.22f,75),steel);
                    for(int j=0;j<6;j++) Part(new Vector3(i*2.71f,3.2f,j*12-5),new Vector3(.29f,.29f,.14f),ivory);
                }
            }
            if(scene.name=="SoloScene1" || scene.name=="SoloScene5" || scene.name=="SoloScene4") return;
            var hits=new Collider[32];
            foreach(var root in scene.GetRootGameObjects())
            foreach(var t in root.GetComponentsInChildren<Transform>(true)){
                if(t.name!="medical_cart" && t.name!="broken_server_rack") continue;
                if(t.GetComponentInChildren<HollowCreekTarget>(true)) continue;
                float angle=scene.name switch {
                    "SoloScene2" when t.name=="medical_cart" => 13,
                    "SoloScene3" when t.name=="medical_cart" => -32,
                    "SoloScene3" when t.name=="broken_server_rack" => 90,
                    "SoloScene4" when t.name=="broken_server_rack" => -8,
                    "SoloScene4" when t.name=="medical_cart" => 19,
                    _=>0
                };
                if(angle==0) continue;
                var old=t.rotation;
                var origin=t.position;
                if(t.gameObject.isStatic || !t.gameObject.activeInHierarchy) continue;
                if(scene.name=="SoloScene2") t.position+=Vector3.left*.4f;
                else if(t.name=="broken_server_rack") t.position+=scene.name=="SoloScene3"
                    ? new Vector3(-1.45f,0,1.45f) : Vector3.left*1.4f;
                else t.position+=Vector3.right*(scene.name=="SoloScene3" ? .75f : .5f);
                t.Rotate(Vector3.up,angle,Space.World);
                Physics.SyncTransforms();
                var shapes=t.GetComponentsInChildren<Collider>();
                bool blocked=shapes.Length==0;
                foreach(var c in shapes){
                    var b=c.bounds;
                    int n=scene.GetPhysicsScene().OverlapBox(b.center,b.extents, hits, Quaternion.identity,~0,QueryTriggerInteraction.Collide);
                    blocked |= n==hits.Length;
                    for(int k=0;k<n;k++)
                        if(!hits[k].transform.IsChildOf(t) && hits[k].bounds.max.y>b.min.y+.08f){
                            // A thin horizontal slab already under the prop extends 10 cm above floor zero.
                            var slab=hits[k].bounds;
                            if(!hits[k].isTrigger && slab.max.y<=b.min.y+.101f &&
                               slab.min.x<origin.x && slab.max.x>origin.x && slab.min.z<origin.z && slab.max.z>origin.z &&
                               slab.size.x>5 && slab.size.z>5) continue;
                            blocked=true;
                        }
                }
                if(blocked){
                    t.SetPositionAndRotation(origin,old);
                    Physics.SyncTransforms();
                }
            }
        }
    }
}
