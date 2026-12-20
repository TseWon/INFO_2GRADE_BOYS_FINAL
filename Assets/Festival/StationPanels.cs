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
            t.gameObject.AddComponent<SignSight>();return m;
        }
        static readonly Color steel=new Color(.54f,.57f,.59f),black=new Color(.045f,.059f,.067f);
        public static TextMesh Lift(){
            var panel=new GameObject("Lift controls").transform;
            panel.SetPositionAndRotation(new Vector3(1.65f,1.46f,-18.91f),Quaternion.Euler(0,180,0));
            Piece(panel,PrimitiveType.Cube,Vector3.zero,new Vector3(.25f,.89f,.06f),steel,true);
            for(int i=0;i<5;i++){
                var pos=new Vector3(0,.32f-i*.16f,-.04f);
                Piece(panel,PrimitiveType.Cylinder,pos,new Vector3(.131f,.012f,.131f),steel,true);
                Piece(panel,PrimitiveType.Cylinder,pos-Vector3.forward*.014f,new Vector3(.11f,.006f,.11f),black);
                Label(panel,pos-Vector3.forward*.022f,i==0?"1":"B"+i,.046f);
            }
            var top=new Vector3(1.65f,.91f,-.06f);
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
            t.SetParent(target.transform,true);
        }
    }
}
