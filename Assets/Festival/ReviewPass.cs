using UnityEngine;
using UnityEngine.SceneManagement;
using System.Linq;

namespace HollowCreek
{
    static class ReviewPass
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Init(){
            SceneManager.sceneLoaded-=Install;
            SceneManager.sceneLoaded+=Install;
        }
        static void Install(Scene scene,LoadSceneMode mode){
            if(!scene.path.StartsWith("Assets/Scene/SoloScene"))return;
            var all=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).ToArray();
            foreach(var t in all)
                if(t.TryGetComponent<TextMesh>(out _) && !t.GetComponent<SignSight>())
                    t.gameObject.AddComponent<SignSight>();
            var group=new GameObject("Festival | perimeter");
            SceneManager.MoveGameObjectToScene(group,scene);
            var wall=all.FirstOrDefault(t=>t.name.StartsWith("SI_02_Walls") || t.name=="Corridor wall");
            var mat=wall && wall.GetComponent<Renderer>()?wall.GetComponent<Renderer>().sharedMaterial:Resources.Load<Material>("D9/Sleeve");
            void Panel(float x,float z,float width,float depth,float height=4,bool visible=true){
                var g=GameObject.CreatePrimitive(PrimitiveType.Cube);
                g.name="Perimeter seal";
                g.transform.SetParent(group.transform,false);
                g.transform.position=new Vector3(x,height*.5f-.05f,z);
                g.transform.localScale=new Vector3(width,height,depth);
                var r=g.GetComponent<Renderer>();
                r.enabled=visible;
                r.sharedMaterial=mat;
            }
            if(scene.name=="SoloScene5"){
                Panel(0,72,8.4f,.2f);
                foreach(int side in new[]{-1,1}){
                    Panel(side*4.04f,66,.18f,12.2f);
                    Panel(side*3.5f,60,1.1f,.2f);
                }
                Panel(0,-13,6,.2f);
                Panel(12,57,2.2f,.12f,1.5f);
                Panel(39,100,.12f,2.2f,1.5f);
            }
            if(scene.name=="SoloScene4"){
                Panel(45,0,.25f,16.4f);
                Panel(128.6f,0,.2f,7.2f);
                foreach(int side in new[]{-1,1}){
                    Panel(50.6f,side*8.1f,11,.2f);
                    Panel(81.3f,side*10.6f,50.4f,.2f);
                    Panel(117.5f,side*3.6f,22,.2f);
                }
            }
            if(scene.name!="SoloScene2")return;
            Panel(0,24.65f,10,.25f,4.6f);
            for(int i=-1;i<=1;i+=2){
                Panel(i*16.02f,4.3f,.16f,14.3f,4.5f,false);
                Panel(i*21.1f,0,.2f,52,5,false);
                Panel(0,i*25.9f,42,.2f,5,false);
            }
            foreach(var t in all){
                if(t.name.StartsWith("Ground lab tiled wall"))t.position+=Vector3.ProjectOnPlane(-t.position,Vector3.up).normalized*.018f;
                if(t.name=="Steel table") t.gameObject.SetActive(false);
                if(t.name!="Exterior Glass"&&!t.name.StartsWith("SI_03_Glazing"))continue;
                var r=t.GetComponent<MeshRenderer>();
                if(!r)continue;
                if(!t.GetComponent<Collider>()){
                    if(t.name=="Exterior Glass")t.gameObject.AddComponent<BoxCollider>();
                    else t.gameObject.AddComponent<MeshCollider>().sharedMesh=t.GetComponent<MeshFilter>().sharedMesh;
                }
                var props=new MaterialPropertyBlock();
                r.GetPropertyBlock(props);
                props.SetFloat("_Glossiness",.92f);
                props.SetFloat("_Metallic",.18f);
                r.SetPropertyBlock(props);
            }
            var tables=all.Where(t=>t.name.StartsWith("Walnut Round Table -")).OrderBy(t=>t.position.x).ToArray();
            if(tables.Length!=2)return;
            int index=0;
            foreach(var t in all){
                if(!t.name.EndsWith("_Model") || !t.parent || !t.gameObject.activeInHierarchy)continue;
                var root=t.parent;
                if(!t.name.EndsWith("_MeshyHQ_Model") && root.name!=t.name.Replace("_Model","") &&
                    !root.name.StartsWith("B04_") && !root.name.StartsWith("B05_"))continue;
                if(root.GetComponentInChildren<HollowCreekTarget>(true))continue;
                var r=t.GetComponentInChildren<MeshRenderer>();
                if(!r||index>=24)continue;
                var table=tables[index%2].GetComponent<Renderer>().bounds;
                int slot=index/2;
                var dest=new Vector3(table.center.x+(slot%4-1.5f)*.94f,table.max.y,table.center.z+(slot/4-1)*1.04f);
                var size=r.bounds.size;
                t.localScale*=Mathf.Min(1,.78f/Mathf.Max(size.x,size.y,size.z));
                var b=r.bounds;
                t.position+=dest-new Vector3(b.center.x,b.min.y,b.center.z);
                foreach(var c in root.GetComponentsInChildren<Collider>())
                    if(!c.isTrigger && (c.transform==root || c.transform.IsChildOf(t)))c.enabled=false;
                index++;
            }
        }
    }
}
