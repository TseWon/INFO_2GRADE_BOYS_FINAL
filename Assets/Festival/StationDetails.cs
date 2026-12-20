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
                // Gate gantry above the moving leaves and a weather hood over the reader.
                Part(new Vector3(0,4.35f,-80),new Vector3(11,.32f,1.3f),steel);
                Part(new Vector3(0,4.55f,-80),new Vector3(11.2f,.1f,1.46f),Color.white);
                Part(new Vector3(0,4.1f,-80.58f),new Vector3(5,.48f,.12f),oxide);
                var sign=new GameObject("Gate lettering").AddComponent<TextMesh>();
                sign.transform.SetParent(group.transform,false);
                sign.transform.position=new Vector3(0,4.1f,-80.66f);
                sign.anchor=TextAnchor.MiddleCenter;
                sign.fontSize=72;
                sign.gameObject.AddComponent<SignSight>();
                sign.characterSize=.041f;
                sign.text="SIGNAL : ZERO    /    RESTRICTED";
                for(int i=-1;i<=1;i+=2){
                    Part(new Vector3(i*5.24f,2.1f,-80),new Vector3(.23f,4.2f,.36f),steel);
                    Part(new Vector3(i*5.24f,1.28f,-80.19f),new Vector3(.24f,.43f,.04f),ivory);
                }
                Part(new Vector3(1.5f,2.95f,-61.45f),new Vector3(1.55f,.11f,1.1f),steel);
            }
            if(scene.name=="SoloScene2"){
                Part(new Vector3(0,2.81f,-18.4f),new Vector3(3.3f,.16f,.33f),steel);
                Part(new Vector3(0,2.68f,-18.4f),new Vector3(2,.08f,.3f),ivory);
            }
            if(scene.name=="SoloScene4"){
                // Archive folders on the prison route desks, away from the central cage.
                foreach(float x in new[]{104f,84f,62f}){
                    Part(new Vector3(x-.55f,.8775f,x==62?0:2),new Vector3(.32f,.035f,.4f),oxide,12);
                    Part(new Vector3(x-.53f,.8995f,x==62?0:2),new Vector3(.28f,.009f,.36f),ivory,-7);
                }
            }
            if(scene.name=="SoloScene5"){
                for(int i=-1;i<=1;i+=2){
                    Part(new Vector3(i*2.84f,1.08f,25),new Vector3(.05f,.14f,75),oxide);
                    Part(new Vector3(i*2.72f,3.21f,25),new Vector3(.24f,.22f,75),steel);
                    for(int j=0;j<6;j++) Part(new Vector3(i*2.71f,3.2f,j*12-5),new Vector3(.29f,.29f,.14f),ivory);
                }
            }
            if(scene.name=="SoloScene1" || scene.name=="SoloScene5") return;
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
