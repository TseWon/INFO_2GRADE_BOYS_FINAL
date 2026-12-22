using UnityEngine;
using System.Collections.Generic;

namespace HollowCreek
{
    public sealed partial class HollowCreekCampaign
    {
        void WreckFacility()
        {
            var rng = new System.Random(2718);
            float R(float lo,float hi) => Mathf.Lerp(lo,hi,(float)rng.NextDouble());
            var site = new GameObject("Containment breach").transform;
            Material FinishDamage(Color color,bool weather=false)
            {
                var mat = new Material(Resources.Load<Material>("D9/Sleeve"));
                if(weather) mat.shader=Resources.Load<Shader>("D9/WeatheredStation");
                mat.mainTexture=Texture2D.whiteTexture;
                mat.color=color;
                if(weather) mat.SetFloat("_SnowAmount",0);
                else mat.SetFloat("_Glossiness",.55f);
                site.gameObject.AddComponent<PropMaterialLifetime>().owned=mat;
                return mat;
            }
            var rust=FinishDamage(new Color(.22f,.225f,.21f),true);
            var iron=FinishDamage(new Color(.19f,.17f,.15f),true);
            var blood=FinishDamage(new Color(.39f,.024f,.012f));
            var cut=FinishDamage(new Color(.034f,.018f,.014f));
            var edge=FinishDamage(new Color(.6f,.64f,.61f));
            var ice=FinishDamage(new Color(.39f,.69f,.75f));
            Material lid=null,led=null;
            foreach(var root in gameObject.scene.GetRootGameObjects())
            foreach(var t in root.GetComponentsInChildren<Transform>(true)){
                string n=t.name;
                if(n=="Ceiling panel · 58"){
                    var old=t.GetComponent<Renderer>().sharedMaterial;
                    lid=new Material(Resources.Load<Shader>("D9/LabTileWorld")){mainTexture=old.mainTexture,color=old.color*.64f};
                    site.gameObject.AddComponent<PropMaterialLifetime>().owned=lid;
                }
                if(n is "Light housing" or "B1 ceiling" or "B2 ceiling" or "B2 emergency stair | W | lintel" ||
                   n.StartsWith("Ceiling panel ·") || n.EndsWith("| ceiling")){
                    t.gameObject.SetActive(false);
                    continue;
                }
                if(!t.TryGetComponent<MeshRenderer>(out var surface))continue;
                if(n=="LED diffuser"){
                    if(!led){
                        led=new Material(surface.sharedMaterial);
                        led.SetColor("_EmissionColor",led.GetColor("_EmissionColor")*.5f);
                        led.color*=.5f;
                        site.gameObject.AddComponent<PropMaterialLifetime>().owned=led;
                    }
                    surface.sharedMaterial=led;
                }
                if(n.StartsWith("Ceramic wall tile") && t.position.x>44 && t.position.x<57)
                    surface.enabled=false;
                if(n=="Perimeter seal" && t.position.x<56 && t.position.x>44) surface.enabled=false;
                if(n.StartsWith("B2 ") && n.EndsWith("lintel"))surface.sharedMaterial=rust;
            }
            var dark=FinishDamage(new Color(.033f,.039f,.043f));
            var black=FinishDamage(Color.black);
            foreach(var m in new[]{dark,black}){
                m.SetFloat("_Glossiness",0);m.SetFloat("_Metallic",0);
                m.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");m.EnableKeyword("_GLOSSYREFLECTIONS_OFF");
            }
            var roof=Instantiate(Resources.Load<GameObject>("D9/BreachRoof"),site,false);
            foreach(var r in roof.GetComponentsInChildren<MeshRenderer>())
                r.sharedMaterial=r.name switch{
                    "Roof"=>lid?lid:rust,"Shaft"=>dark,"Void"=>black,"Steel"=>iron,_=>rust};
            var verts=new List<Vector3>();
            var faces=new Dictionary<Material,List<int>>();
            void Tri(Material m,Vector3 a,Vector3 b,Vector3 c)
            {
                if(!faces.TryGetValue(m,out var ids)) faces[m]=ids=new List<int>();
                int i=verts.Count;
                verts.Add(a);verts.Add(b);verts.Add(c);
                verts.Add(c);verts.Add(b);verts.Add(a);
                for(int j=0;j<6;j++) ids.Add(i+j);
            }
            void Spot(Vector3 p,Vector3 u,Vector3 v)
            {
                var prev=p+u;
                for(int i=1;i<=13;i++){
                    float a=i*Mathf.PI*2/13;
                    var next=i==13?p+u:p+(u*Mathf.Cos(a)+v*Mathf.Sin(a))*R(.63f,1.24f);
                    Tri(blood,p,prev,next);prev=next;
                }
            }
            Vector3 up=Vector3.up;
            void Trail(Vector3 start,Vector3 dir)
            {
                var side=Vector3.Cross(up,dir);
                for(int i=0;i<76;i++){
                    float d=R(0,1);
                    var p=start+dir*(d*4)+side*(R(-.33f,.33f)+.18f*Mathf.Sin(d*8));
                    float s=i%10==0?.16f:R(.009f,.05f);
                    Spot(p+up*R(.026f,.029f),side*s,dir*s*R(1,2.8f));
                }
            }
            void Claws(Vector3 p,Vector3 along,Vector3 normal)
            {
                for(int i=0;i<4;i++){
                    var a=p+along*(i*.14f)+up*R(-.08f,.08f);
                    var b=a+along*.43f-up*.46f+normal*.025f;
                    var c=b+along*R(.33f,.62f)-up*R(.55f,.94f);
                    var w=along*.038f;
                    Tri(edge,a,b-w*1.45f,c);
                    Tri(cut,a+normal*.006f,b-w,c+normal*.006f);
                    Tri(cut,a,b+w,c);
                    Tri(blood,b,b+w*.62f,b-up*R(.29f,.85f));
                    for(int j=0;j<14;j++){
                        float s=R(.004f,.032f);
                        Spot(b+up*R(-.5f,.19f)+along*R(-.34f,.33f),along*s,up*s*R(1,3));
                    }
                }
            }
            void BreakWindow(Transform frame)
            {
                foreach(Transform part in frame){
                    var r=part.GetComponent<Renderer>();
                    if(!r)continue;
                    var scale=part.localScale;
                    if(scale.z<.04f){
                        r.enabled=false;
                        float width=scale.x;
                        int count=Mathf.CeilToInt(width*5);
                        for(int j=0;j<count;j++){
                            float x=width*((float)j/count-.5f);
                            foreach(int sign in new[]{-1,1}){
                                float y=1.8f+sign*.88f;
                                var a=frame.TransformPoint(x,y,0);
                                var b=frame.TransformPoint(x+width/count,y,0);
                                var c=frame.TransformPoint(x+R(-.08f,.25f),y-sign*R(.035f,.48f),R(-.09f,.09f));
                                Tri(part.GetComponent<Renderer>().sharedMaterial,a,b,c);
                                Tri(ice,a,a+frame.right*.013f,c);
                                for(int k=0;k<3;k++){
                                    var p=frame.TransformPoint(x+R(-.17f,.17f),R(.03f,.045f),sign*R(.21f,1.43f));
                                    var d=Quaternion.Euler(0,R(0,360),0)*Vector3.right*R(.042f,.235f);
                                    Tri(k==1?edge:ice,p,p+d,p+Vector3.Cross(d,up)*R(.18f,.67f)+up*.011f);
                                }
                            }
                        }
                    }else{
                        r.sharedMaterial=scale.z>.25f?rust:iron;
                        if(scale.x<.11f && R(0,1)<.64f){
                            part.localScale=new Vector3(scale.x,R(.56f,1.52f),scale.z);
                            part.localRotation=Quaternion.Euler(R(-26,26),0,R(-30,30));
                            part.localPosition+=up*(.9f-part.localScale.y*.44f);
                        }
                    }
                }
            }
            foreach(var root in gameObject.scene.GetRootGameObjects())
            foreach(var t in root.GetComponentsInChildren<Transform>(true)){
                if(t.name=="Observation window") BreakWindow(t);
                if((t.name.StartsWith("Ceramic wall tile") || t.name.StartsWith("Original wall side") ||
                   ((t.name.StartsWith("B1 ")||t.name.StartsWith("B2 ")) && t.name.Contains("wall")))
                   && t.TryGetComponent<MeshRenderer>(out var wall)) wall.sharedMaterial=rust;
            }
            Claws(new Vector3(1.625f,2.62f,-1.4f),Vector3.back,Vector3.left);
            Claws(new Vector3(-1.625f,2.35f,-5),Vector3.forward,Vector3.right);
            Claws(new Vector3(120,2.6f,-1.625f),Vector3.left,Vector3.forward);
            void Tracks(Vector3 start,Vector3 direction,int count)
            {
                Vector3 side=Vector3.Cross(up,direction);
                for(int i=0;i<count;i++){
                    float sign=i%2==0?1:-1;
                    var foot=start+direction*(i*1.12f)+side*(sign*.29f+.13f*Mathf.Sin(i));
                    var toe=(direction+side*sign*.2f).normalized;
                    Spot(foot,side*.19f,toe*.28f);
                    Spot(foot-toe*.24f,side*.125f,toe*.14f);
                    for(int j=-1;j<=1;j++){
                        var pad=foot+toe*(.29f-.05f*Mathf.Abs(j))+side*(j*.153f);
                        Spot(pad,side*.071f,toe*.104f);
                        Tri(blood,pad-side*.04f,pad+side*.04f,pad+toe*R(.16f,.245f)+side*j*.052f);
                    }
                }
            }
            Tracks(new Vector3(120,.032f,0),Vector3.left,11);
            Tracks(new Vector3(98,.032f,-.3f),Vector3.left,6);
            Tracks(new Vector3(0,.032f,1.3f),Vector3.back,8);
            Trail(new Vector3(-.6f,0,1),Vector3.back);
            Trail(new Vector3(119,0,.42f),Vector3.left);
            Trail(new Vector3(84,0,8.5f),Vector3.right);
            Trail(new Vector3(79,0,-2.1f),Vector3.left);
            void Beam(Vector3 pos,Vector3 size,Vector3 angles,Material m,bool solid)
            {
                var beam=GameObject.CreatePrimitive(PrimitiveType.Cube);
                beam.name="Buckled support";
                beam.transform.SetParent(site,false);
                beam.transform.SetPositionAndRotation(pos,Quaternion.Euler(angles));
                beam.transform.localScale=size;
                beam.GetComponent<Renderer>().sharedMaterial=m;
                beam.GetComponent<Collider>().enabled=solid;
            }
            // Torn steel skin, folded toward the corridor around a recessed impact.
            void Dent(Vector3 center,Vector3 normal)
            {
                var tangent=Vector3.Cross(up,normal);
                Vector3 prev=Vector3.zero,first=Vector3.zero;
                for(int j=0;j<=24;j++){
                    float angle=j*Mathf.PI/12;
                    var rim=j==24?first:center+(tangent*Mathf.Cos(angle)*.63f+up*Mathf.Sin(angle)*.5f)*R(.72f,1.24f)+normal*R(.09f,.24f);
                    if(j==0) first=rim;
                    else{
                        var a=prev-normal*Vector3.Dot(prev-center,normal);
                        var b=rim-normal*Vector3.Dot(rim-center,normal);
                        Tri(iron,a,prev,rim);Tri(rust,a,rim,b);
                        Tri(j%4==0?iron:cut,prev,rim,center+normal*.018f);
                        Tri(edge,prev,rim,rim+normal*.018f);
                    }
                    prev=rim;
                }
            }
            Dent(new Vector3(-1.63f,1.5f,-1.6f),Vector3.right);
            Dent(new Vector3(117.3f,1.6f,1.63f),Vector3.back);
            foreach(float z in new[]{-4.8f,10.5f}){
                Beam(new Vector3(-.93f,3.29f,z),new Vector3(1.91f,.15f,.21f),new Vector3(0,0,-21),iron,false);
                Beam(new Vector3(.62f,3.12f,z),new Vector3(1.45f,.15f,.21f),new Vector3(0,0,14),iron,false);
                for(int i=0;i<5;i++){
                    float h=R(.35f,.94f);
                    Beam(new Vector3(-.5f+i*.16f,3.07f-h*.5f,z),new Vector3(.025f,h,.025f),new Vector3(7,0,R(-14,14)),iron,false);
                }
            }
            void CollapseAt(Vector3 center,bool sideways)
            {
                var turn=Quaternion.Euler(0,sideways?90:0,0);
                for(int i=0;i<10;i++){
                    var mount=new GameObject("Fractured concrete").transform;
                    mount.SetParent(site,false);
                    var model=ReviewedProps.Create("BrokenSlab",mount);
                    if(!model)continue;
                    var parts=model.GetComponentsInChildren<Renderer>();
                    if(parts.Length==0)continue;
                    var bounds=parts[0].bounds;
                    foreach(var part in parts)bounds.Encapsulate(part.bounds);
                    model.transform.position-=bounds.center;
                    float s=i<6?1.65f:R(.45f,1.05f);
                    mount.localScale=new Vector3(s/bounds.size.x,s*.8f/bounds.size.y,s/bounds.size.z);
                    mount.position=center+turn*new Vector3(i<6?(i%2==0?-.8f:.8f):R(-1.4f,1.4f),
                        i<6?.49f+i/2*.92f:s*.28f,i<6?R(-.3f,.3f):R(-1.8f,1.8f));
                    mount.rotation=turn*Quaternion.Euler(R(-24,24),R(-40,40),R(-31,31));
                }
                for(int i=0;i<4;i++)
                    Beam(center+turn*new Vector3(0,1.4f+i*.32f,R(-.9f,.9f)),new Vector3(4,.19f,.24f),
                         new Vector3(0,sideways?90:0,i%2==0?32:-27),iron,true);
                var blocker=site.gameObject.AddComponent<BoxCollider>();
                blocker.center=center+up*1.8f;
                blocker.size=sideways?new Vector3(1.2f,3.6f,3.55f):new Vector3(3.6f,3.6f,1.2f);
            }
            CollapseAt(new Vector3(86,0,8.75f),true);
            CollapseAt(new Vector3(0,0,12),false);
            var mesh=new Mesh { name="Shattered glass and attack marks",indexFormat=UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.SetVertices(verts);mesh.subMeshCount=faces.Count;
            var materials=new List<Material>();
            foreach(var pair in faces){
                mesh.SetTriangles(pair.Value,materials.Count);materials.Add(pair.Key);
            }
            mesh.RecalculateNormals();mesh.RecalculateBounds();
            site.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            site.gameObject.AddComponent<MeshRenderer>().sharedMaterials=materials.ToArray();
            site.gameObject.AddComponent<PropMaterialLifetime>().ownedMesh=mesh;
        }
    }
}
