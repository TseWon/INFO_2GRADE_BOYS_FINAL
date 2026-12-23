using UnityEngine;
namespace HollowCreek
{
    internal static class StationPanels
    {
        static Transform Piece(Transform parent, PrimitiveType type, Vector3 at, Vector3 size, Color color, bool metal=false)
        {
            var g=GameObject.CreatePrimitive(type);
            g.GetComponent<Collider>().enabled=false;
            var t=g.transform;t.SetParent(parent,false);t.localPosition=at;t.localScale=size;
            if(type==PrimitiveType.Cylinder)t.localRotation=Quaternion.Euler(90,0,0);
            var mat=g.GetComponent<Renderer>().material;
            mat.color=color;mat.SetFloat("_Metallic",metal?.74f:.08f);mat.SetFloat("_Glossiness",metal?.48f:.19f);
            g.AddComponent<PropMaterialLifetime>().owned=mat;
            return t;
        }
        static TextMesh Label(Transform parent,Vector3 at,string text,float size){
            var t=new GameObject("Legend").transform;t.SetParent(parent,false);t.localPosition=at;
            var m=t.gameObject.AddComponent<TextMesh>();m.text=text;m.anchor=TextAnchor.MiddleCenter;
            m.fontSize=80;m.characterSize=size/6;m.color=new Color(1,.72f,.29f);
            t.gameObject.AddComponent<SignSight>();
            return m;
        }
        static readonly Color steel=new Color(.54f,.57f,.59f),black=new Color(.045f,.059f,.067f);
        static Transform leaf;
        public static System.Collections.IEnumerator EntryMotion(){
            if(!leaf)yield break;

            for(float t=0;t<2;t+=Time.deltaTime){
                leaf.rotation=Quaternion.Euler(0,-Mathf.SmoothStep(0,89,t/2),0);
                yield return null;
            }
            leaf.rotation=Quaternion.Euler(0,-89,0);
            yield return new WaitForSeconds(.25f);
        }
        public static Vector3 ButtonPosition => new Vector3(-1.64f,1.5f,-20.55f);
        // Assemble both chapters at the boarding coordinates, then move the whole car.
        public static Transform CreateCar(float height,out BoxCollider barrier,out TextMesh indicator,
            out Transform left,out Transform right,out float travel)
        {
            var car=new GameObject("Station elevator").transform;
            barrier=Cabin(car);
            indicator=Lift(car,height);
            left=right=null;
            travel=1.21f;
            var doors=ReviewedProps.Create("Door",car);
            if(!doors)return car;
            doors.transform.SetPositionAndRotation(new Vector3(0,1.54f,-19.07f),Quaternion.Euler(0,180,0));
            var parts=doors.GetComponentsInChildren<MeshRenderer>();
            if(parts.Length==0)return car;
            Bounds FrameBounds(){
                var bounds=parts[0].bounds;
                foreach(var part in parts)bounds.Encapsulate(part.bounds);
                return bounds;
            }
            doors.transform.localScale*=height/Mathf.Max(.001f,FrameBounds().size.y);
            var frame=FrameBounds();
            doors.transform.position+=new Vector3(-frame.center.x,.1f-frame.min.y,0);
            travel=Mathf.Min(frame.extents.x+.04f,1.74f);
            foreach(var panel in parts){
                if(panel.name=="Frame")continue;
                if(panel.bounds.center.x<0)left=panel.transform;
                else right=panel.transform;
            }
            return car;
        }
        // Keep the landing door and controls at their authored heights.
        internal const float RoofRise=1.5f;
        static BoxCollider Cabin(Transform car){
            var model=ReviewedProps.Create("Cabin",car);
            if(model){
                // Preserve the FBX axis conversion. Local Y is depth, Z is height.
                var r=model.GetComponentInChildren<Renderer>();
                var b=r.bounds.size;
                model.transform.localScale=Vector3.Scale(model.transform.localScale,new Vector3(3.86f/b.x,6.65f/b.z,(4.35f+RoofRise)/b.y));
                var box=r.bounds;
                model.transform.position+=new Vector3(-box.center.x,.04f-box.min.y,-19.16f-box.max.z);
            }
            var light=new GameObject("Cab light").AddComponent<Light>();
            light.transform.SetParent(car,false);
            light.transform.position=new Vector3(0,3,-21);
            light.range=4;light.intensity=1.2f;light.color=new Color(1,.84f,.69f);
            BoxCollider Block(Vector3 p,Vector3 size){
                var c=new GameObject("Cab boundary").AddComponent<BoxCollider>();
                c.transform.SetParent(car,false);c.transform.position=p;c.size=size;return c;
            }
            foreach(int side in new[]{-1,1}){
                Block(new Vector3(side*1.8f,2+RoofRise/2,-22.37f),new Vector3(.2f,4+RoofRise,6.78f));
                var trim=Piece(car,PrimitiveType.Cube,new Vector3(side*3.14f,2.15f,-18.45f),new Vector3(3.04f,4.42f,.37f),steel,true);
                trim.GetComponent<BoxCollider>().enabled=true;
            }
            Block(new Vector3(0,2+RoofRise/2,-25.52f),new Vector3(4,4+RoofRise,.2f));
            Block(new Vector3(0,.025f,-22.37f),new Vector3(3.6f,.15f,6.78f));
            Piece(car,PrimitiveType.Cube,new Vector3(0,4,-18.45f),new Vector3(3.24f,.7f,.37f),steel,true);
            foreach(int side in new[]{-1,1})
                Piece(car,PrimitiveType.Cube,new Vector3(side*3.02f,2.13f,-19.48f),new Vector3(2.64f,4.26f,.22f),steel,true);
            foreach(int side in new[]{-1,1}){
                var cover=Piece(car,PrimitiveType.Cube,new Vector3(side*4.46f,2.12f,-22.1f),new Vector3(.4f,4.36f,7.4f),steel,true);
                cover.GetComponent<Collider>().enabled=true;
            }
            Piece(car,PrimitiveType.Cube,new Vector3(0,4.12f+RoofRise/2,-19.39f),
                new Vector3(3.85f,RoofRise+.32f,.21f),steel,true);
            return Block(new Vector3(0,2,-19.05f),new Vector3(3.6f,4,.32f));
        }
        static TextMesh Lift(Transform car,float height){
            var panel=new GameObject("Lift controls").transform;
            float scale=height/3.1f;

            panel.SetParent(car,false);
            panel.localScale=Vector3.one*scale;
            panel.SetPositionAndRotation(ButtonPosition,Quaternion.Euler(0,-90,0));
            Piece(panel,PrimitiveType.Cube,Vector3.zero,new Vector3(.25f,.89f,.06f),steel,true);
            for(int i=0;i<5;i++){
                var pos=new Vector3(0,.32f-i*.16f,-.04f);
                Piece(panel,PrimitiveType.Cylinder,pos,new Vector3(.131f,.012f,.131f),steel,true);
                Piece(panel,PrimitiveType.Cylinder,pos-Vector3.forward*.014f,new Vector3(.11f,.006f,.11f),black);
                Label(panel,pos-Vector3.forward*.029f,i==0?"1":"B"+i,.046f);
            }
            var top=new Vector3(0,.63f,-.06f);
            Piece(panel,PrimitiveType.Cube,top,new Vector3(1.1f,.29f,.07f),steel,true);
            Piece(panel,PrimitiveType.Cube,top-Vector3.forward*.04f,new Vector3(1.06f,.25f,.022f),black);
            return Label(panel,top-Vector3.forward*.06f,"1",.16f);
        }
        public static void Pad(HollowCreekTarget target){
            var t=new GameObject("Security keypad").transform;
            t.position=target.transform.position-Vector3.forward*.22f;
            Piece(t,PrimitiveType.Cube,Vector3.zero,new Vector3(.45f,.72f,.07f),steel,true);
            Piece(t,PrimitiveType.Cube,new Vector3(0,0,-.04f),new Vector3(.35f,.55f,.03f),black);
            for(int i=0;i<12;i++){
                var pos=new Vector3((i%3-1)*.104f,.124f-(i/3)*.102f,-.067f);
                Piece(t,PrimitiveType.Cube,pos,new Vector3(.085f,.082f,.023f),new Color(.12f,.19f,.21f));
                Label(t,pos-Vector3.forward*.014f,"123456789*0#"[i].ToString(),.05f);
            }
            for(int i=0;i<3;i++)Piece(t,PrimitiveType.Sphere,new Vector3((i-1)*.09f,.22f,-.06f),Vector3.one*.036f,i==0?Color.red:i==1?Color.yellow:Color.green);
            var glow=new GameObject("Password glow").AddComponent<Light>();
            glow.transform.position=t.position-Vector3.forward*.32f;
            glow.color=new Color(1,.73f,.38f);glow.range=.95f;glow.intensity=1.25f;
            t.SetParent(target.transform,true);
            leaf=new GameObject("Original airlock hinge").transform;
            leaf.position=new Vector3(-1.36f,2.065f,-61.02f);
            foreach(var root in target.gameObject.scene.GetRootGameObjects()){
                if(root.name!="Surface Research Station - Snow Site")continue;
                foreach(var f in root.GetComponentsInChildren<MeshFilter>(true)){
                    if(!f.name.StartsWith("Command_Access__"))continue;
                    string key="D9/"+f.name;
                    var fixedPart=Resources.Load<Mesh>(key+"_Fixed");
                    if(!fixedPart)continue;
                    f.sharedMesh=fixedPart;
                    var part=Resources.Load<Mesh>(key+"_Leaf");
                    if(!part)continue;
                    var g=new GameObject(f.name+" moving");
                    g.transform.SetParent(f.transform,false);
                    g.transform.SetParent(leaf,true);
                    g.AddComponent<MeshFilter>().sharedMesh=part;
                    g.AddComponent<MeshRenderer>().sharedMaterial=f.GetComponent<MeshRenderer>().sharedMaterial;
                }
            }
            Piece(null,PrimitiveType.Cube,new Vector3(0,2.065f,-58.12f),new Vector3(3.4f,2.6f,.06f),Color.black);
            foreach(int up in new[]{-1,1})
                Piece(null,PrimitiveType.Cube,new Vector3(0,2.065f+up*1.14f,-59.57f),new Vector3(2.9f,.04f,2.85f),Color.black);
            foreach(int side in new[]{-1,1})
                Piece(null,PrimitiveType.Cube,new Vector3(side*1.44f,2.065f,-59.57f),new Vector3(.06f,2.6f,2.85f),Color.black);
        }
    }
}
