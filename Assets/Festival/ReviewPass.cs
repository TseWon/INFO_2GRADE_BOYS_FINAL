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
        static Material steel,book;
        static Material Finish(bool metal){
            var m=new Material(Resources.Load<Material>("D9/Sleeve"));
            var tex=new Texture2D(256,256,TextureFormat.RGB24,true);
            for(int y=0;y<256;y++)
            for(int x=0;x<256;x++){
                float tone=.7f+.5f*Mathf.PerlinNoise(x*(metal?.025f:.31f),y*.38f);
                if(metal && (x<2||y<2))tone*=.45f;
                if(!metal && x<19)tone*=.57f;
                if(!metal && (x==22||x==246) && y%8<5)tone*=2;
                tex.SetPixel(x,y,(metal?new Color(.51f,.56f,.57f):new Color(.38f,.22f,.11f))*tone);
            }
            tex.Apply(true,true);
            m.mainTexture=tex;m.color=Color.white;
            m.SetFloat("_Metallic",metal?.76f:0);
            m.SetFloat("_Glossiness",metal?.41f:.17f);
            return m;
        }
        static void DuctFinish(Transform t){
            var filter=t.GetComponent<MeshFilter>();
            if(!filter || !filter.sharedMesh || filter.sharedMesh.vertexCount!=24)return;
            // Trim the overlapping inner corner on the visual mesh only.
            var mesh=filter.mesh;
            var points=mesh.vertices;
            var normals=mesh.normals;
            var uv=mesh.uv;
            bool trim=t.name=="Duct floor B"||t.name=="Duct roof B";
            for(int i=0;i<points.Length;i++){
                if(trim && points[i].x<0)points[i].x+=2.1f/t.localScale.x;
                if((t.name=="Duct floor A"||t.name=="Duct roof A") && points[i].z>0)
                    points[i].z+=.1f/t.localScale.z;
                var p=t.TransformPoint(points[i]);
                var n=normals[i];
                uv[i]=new Vector2(Mathf.Abs(n.x)>.5f?p.z:p.x,Mathf.Abs(n.y)>.5f?p.z:p.y)/1.5f;
            }
            mesh.vertices=points;
            mesh.uv=uv;
            mesh.RecalculateBounds();
            t.gameObject.AddComponent<PropMaterialLifetime>().ownedMesh=mesh;
        }
        static void Fracture(Transform wall){
            // The prison landing faces the positive X side of the barrier.
            var mat=new Material(Resources.Load<Material>("D9/Sleeve"));
            mat.mainTexture=Texture2D.whiteTexture;
            mat.color=new Color(.045f,.038f,.031f);
            wall.gameObject.AddComponent<PropMaterialLifetime>().owned=mat;
            void Branch(float width,params Vector2[] path){
                var stroke=new GameObject("Fracture").AddComponent<LineRenderer>();
                stroke.transform.SetParent(wall,false);
                stroke.useWorldSpace=false;
                stroke.sharedMaterial=mat;
                stroke.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                stroke.startWidth=width;stroke.endWidth=.0015f;
                stroke.numCornerVertices=2;
                stroke.positionCount=path.Length;
                for(int i=0;i<path.Length;i++)
                    stroke.SetPosition(i,new Vector3(.52f,path[i].y,path[i].x));
            }
            Branch(.015f,new Vector2(-.08f,.29f),new Vector2(-.22f,.26f),new Vector2(-.28f,.34f),new Vector2(-.47f,.38f));
            Branch(.014f,new Vector2(.08f,-.09f),new Vector2(.19f,-.13f),new Vector2(.26f,-.08f),new Vector2(.41f,-.18f));
            Branch(.012f,new Vector2(.14f,-.34f),new Vector2(.09f,-.39f),new Vector2(.12f,-.5f));
            Branch(.009f,new Vector2(-.17f,-.1f),new Vector2(-.23f,-.27f),new Vector2(-.4f,-.35f));
            Branch(.009f,new Vector2(.31f,.24f),new Vector2(.32f,.36f),new Vector2(.44f,.46f));
            Branch(.022f,new Vector2(-.12f,.5f),new Vector2(-.06f,.35f),new Vector2(-.08f,.29f),new Vector2(.02f,.13f),new Vector2(-.015f,.04f),new Vector2(.08f,-.09f),new Vector2(.07f,-.18f),new Vector2(.14f,-.34f));
            Branch(.006f,new Vector2(.02f,.13f),new Vector2(.14f,.19f),new Vector2(.19f,.16f),new Vector2(.31f,.24f));
            Branch(.005f,new Vector2(-.015f,.04f),new Vector2(-.16f,-.03f),new Vector2(-.17f,-.1f),new Vector2(-.27f,-.17f));
        }
        static void Install(Scene scene,LoadSceneMode mode){
            if(!scene.path.StartsWith("Assets/Scene/SoloScene"))return;
            var all=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).ToArray();
            foreach(var t in all)
                if(t.TryGetComponent<TextMesh>(out _) && !t.GetComponent<SignSight>())
                    t.gameObject.AddComponent<SignSight>();
            var group=new GameObject("Festival | perimeter");
            var desks=all.Where(t=>t.name=="Research desk").Select(t=>t.GetComponent<Renderer>()).Where(r=>r).ToArray();
            foreach(var t in all)
                if(t.TryGetComponent<HollowCreekTarget>(out var target))ReviewedProps.Dress(target,desks);
            foreach(var t in all){
                if(!t.TryGetComponent<MeshRenderer>(out var surface))continue;
                if(scene.name=="SoloScene5" && t.name.StartsWith("Duct ")){
                    surface.sharedMaterial=steel?steel:(steel=Finish(true));
                    DuctFinish(t);
                }
                if(scene.name=="SoloScene3" && t.TryGetComponent<HollowCreekTarget>(out var wallTarget)
                   && wallTarget.interaction==Interaction.WeakWall) Fracture(t);
                if(t.TryGetComponent<HollowCreekTarget>(out var item) &&
                   (item.interaction==Interaction.Profile || (int)item.interaction>=(int)Interaction.Note1 && (int)item.interaction<=(int)Interaction.Note4))
                    surface.sharedMaterial=book?book:(book=Finish(false));
            }
            SceneManager.MoveGameObjectToScene(group,scene);
            var wall=all.FirstOrDefault(t=>t.name.StartsWith("SI_02_Walls") || t.name=="Corridor wall");
            var mat=wall && wall.GetComponent<Renderer>()?wall.GetComponent<Renderer>().sharedMaterial:Resources.Load<Material>("D9/Sleeve");
            void Panel(float x,float z,float width,float depth,float height=4,bool visible=true){
                var g=visible ? GameObject.CreatePrimitive(PrimitiveType.Cube) : new GameObject();
                if(!visible) g.AddComponent<BoxCollider>();
                g.name="Perimeter seal";
                g.transform.SetParent(group.transform,false);
                g.transform.position=new Vector3(x,height*.5f-.05f,z);
                g.transform.localScale=new Vector3(width,height,depth);
                var r=g.GetComponent<Renderer>();
                if(r) r.sharedMaterial=mat;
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
                    Panel(117.5f,side*3.6f,22,.2f,4,false);
                }
            }
            if(scene.name=="SoloScene1")
                foreach(var t in all)
                    if(t.TryGetComponent<TextMesh>(out var sign) && (sign.text.Contains("ACCESS CONTROL") || sign.text.Contains("SURFACE ACCESS")))t.gameObject.SetActive(false);
            if(scene.name!="SoloScene2")return;
            Panel(0,25,42,.25f,5,false);
            Panel(0,-27,42,.25f,5,false);
            foreach(int side in new[]{-1,1}){
                Panel(side*21,-1,.22f,52,5,false);
                Panel(side*16.1f,5,.2f,17.5f,5,false);
            }
            foreach(var t in all){
                if(t.name=="Snow-covered ground 400 x 400 m" || t.name=="Snowfall ground collision plane" || t.name=="Snow ground collision") t.gameObject.SetActive(true);
                if(t.name=="Laboratory Prop Expansion" || t.name=="Laboratory Fixtures & Missing Props" || t.name.StartsWith("SI_06_Elevator")) t.gameObject.SetActive(false);
                if(t.name.StartsWith("LED ceiling panel") && Mathf.Abs(t.position.x)>13 && t.position.z>-10 && t.position.z<12){
                    var sign=Mathf.Sign(t.position.x);
                    bool diagonal=t.position.z<0;
                    if(diagonal)t.position=new Vector3(sign*12.83f,t.position.y,-7);
                    var diffuser=t.GetComponentInChildren<MeshRenderer>();
                    if(diffuser && diffuser.bounds.size.x>diffuser.bounds.size.z)t.Rotate(Vector3.up,90,Space.World);
                    if(diagonal)t.Rotate(Vector3.up,sign*21,Space.World);
                }
            }
            foreach(var t in all){
                if(t.name.StartsWith("Ground lab tiled wall"))t.position+=Vector3.ProjectOnPlane(-t.position,Vector3.up).normalized*.018f;
                if(t.name=="Steel table") t.gameObject.SetActive(false);
                if(t.name!="Exterior Glass"&&!t.name.StartsWith("SI_03_Glazing"))continue;
                var r=t.GetComponent<MeshRenderer>();
                if(!r)continue;
                if(!t.GetComponent<Collider>()){
                    if(t.name=="Exterior Glass")t.gameObject.AddComponent<BoxCollider>();
                    else {
                        // A static batch includes unrelated geometry, including the lift entrance.
                        var glazing=Resources.Load<Mesh>("D9/ObservationCollision");
                        if(glazing)t.gameObject.AddComponent<MeshCollider>().sharedMesh=glazing;
                    }
                }
                var props=new MaterialPropertyBlock();
                r.GetPropertyBlock(props);
                props.SetFloat("_Glossiness",.92f);
                props.SetFloat("_Metallic",.18f);
                r.SetPropertyBlock(props);
            }
            var tables=all.Where(t=>t.name.StartsWith("Walnut Round Table -")).OrderBy(t=>t.position.x).ToArray();
            if(tables.Length!=2)return;
            foreach(var table in tables){
                table.localScale*=.66f;
                table.position+=new Vector3(Mathf.Sign(table.position.x)*1.55f,.15f,1.65f);
            }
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
                var dest=new Vector3(table.center.x+(slot%4-1.5f)*.60f,table.max.y,table.center.z+(slot/4-1)*.64f);
                var size=r.bounds.size;
                t.localScale*=Mathf.Min(1,.51f/Mathf.Max(size.x,size.y,size.z));
                var b=r.bounds;
                t.position+=dest-new Vector3(b.center.x,b.min.y,b.center.z);
                foreach(var c in root.GetComponentsInChildren<Collider>())
                    if(!c.isTrigger && (c.transform==root || c.transform.IsChildOf(t)))c.enabled=false;
                index++;
            }
        }
    }
}
