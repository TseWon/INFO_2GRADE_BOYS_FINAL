using UnityEngine;

namespace FacilityEscape
{
    public sealed partial class MultiEscapeCampaign
    {
        Transform booths;
        readonly Transform[] cuts = new Transform[2], sparks = new Transform[2];
        readonly Light[] alarms = new Light[2];
        bool inBooth, folded;
        readonly Transform[] notes = new Transform[2];
        readonly float[] reveal = new float[2];

        Transform EvidenceModel(Transform parent, string key, Vector3 center, Vector3 size)
        {
            var prefab = Resources.Load<GameObject>("Isolation/"+key+"/"+key);
            if (!prefab) { Debug.LogError("Missing isolation prop: "+key); return null; }
            var pivot = new GameObject(key).transform;
            pivot.SetParent(parent,false);
            var model = Instantiate(prefab,pivot,false);
            var meshes=model.GetComponentsInChildren<Renderer>();
            var albedo=Resources.Load<Texture2D>("Isolation/"+key+"/"+key+"_textures/base_color");
            if (albedo)
            {
                var surface=new Material(Shader.Find("Standard")) {mainTexture=albedo};
                bool paper=key=="CluePaper";
                surface.SetFloat("_Metallic",paper?0f:.42f);
                surface.SetFloat("_Glossiness",paper?.08f:.32f);
                owned.Add(surface);
                foreach(var mesh in meshes) mesh.sharedMaterial=surface;
            }
            else Debug.LogError("Missing Meshy base color: "+key);
            var bounds=meshes[0].bounds;
            foreach(var mesh in meshes) bounds.Encapsulate(mesh.bounds);
            model.transform.position+=pivot.position-bounds.center;
            var extent=bounds.size;
            pivot.localScale=new Vector3(size.x/Mathf.Max(.001f,extent.x),
                size.y/Mathf.Max(.001f,extent.y),size.z/Mathf.Max(.001f,extent.z));
            pivot.localPosition=center;
            pivot.localRotation=Quaternion.Euler(0,180,0);
            return pivot;
        }

        void TickBooths()
        {
            bool active = State.chapter == EscapeChapter.SafeRoom;
            if (!active)
            {
                if (inBooth && State.chapter == EscapeChapter.Chair) {
                    booths.gameObject.SetActive(false);
                    inBooth = false;
                }
                return;
            }
            if (!inBooth)
            {
                if (!booths) BuildBooths();
                booths.gameObject.SetActive(true);
                inBooth = true;
                folded = false;
                reveal[0]=reveal[1]=0;
                foreach (var player in new[]{playerA,playerB})
                {
                    int index = player == playerA ? 0 : 1;
                    player.GetComponent<MultiEscapeWalk>().Warp(new Vector3(90+index*10,.055f,-2.35f));
                    player.FaceBooth();
                }
            }
            float progress = Mathf.Clamp01(((float)State.roomTime-120)/60);
            for (int i=0;i<2;i++)
            {
                if (notes[i])
                {
                    bool opened=(State.openedCases & (1<<i))!=0;
                    notes[i].gameObject.SetActive(opened);
                    reveal[i]=Mathf.MoveTowards(reveal[i],opened?1:0,Time.unscaledDeltaTime*1.6f);
                    float t=Mathf.SmoothStep(0,1,reveal[i]);
                    notes[i].localPosition=new Vector3(-.92f,1.22f+.46f*t,-.83f-.21f*t);
                    notes[i].localRotation=Quaternion.Euler(-65*t,180,0);
                }
                alarms[i].intensity = progress>0 ? 2.2f+1.5f*Mathf.Sin(Time.unscaledTime*9) : .18f;
                cuts[i].gameObject.SetActive(progress>0);
                sparks[i].gameObject.SetActive(progress>0);
                cuts[i].localScale = new Vector3(.036f,2.3f*progress,.038f);
                cuts[i].localPosition = new Vector3(-2.47f,2.6f-1.15f*progress,3.29f);
                sparks[i].localPosition = new Vector3(-2.47f,2.6f-2.3f*progress,3.24f);
                for(int j=0;j<sparks[i].childCount;j++){
                    float t=Mathf.Repeat(Time.unscaledTime*2.6f+j*.273f,1);
                    sparks[i].GetChild(j).localPosition=new Vector3(Mathf.Sin(j*23)*t*.5f,t*(j%4)*.15f-t*t,-.42f*t);
                }
            }
        }

        void BuildBooths()
        {
            booths=new GameObject("04_Isolation").transform;
            Material Metal(Color c,float gloss=.28f)
            {
                var m=new Material(Shader.Find("Standard")){color=c};
                m.SetFloat("_Metallic",.36f);m.SetFloat("_Glossiness",gloss);owned.Add(m);return m;
            }
            var patina=Resources.Load<Shader>("D9/WeatheredStation");
            var iron=Metal(new Color(.23f,.27f,.28f));
            var enamel=Metal(new Color(.42f,.49f,.46f));
            var dark=Metal(new Color(.078f,.099f,.11f));
            var brass=Metal(new Color(.85f,.5f,.14f));
            if(patina)foreach(var mat in new[]{iron,enamel,dark}){
                mat.shader=patina;mat.SetFloat("_SnowAmount",0);mat.color*=1.5f;
            }
            var white=Glow(new Color(1.4f,1.64f,1.58f));
            var fire=Glow(new Color(4,1.06f,.12f));
            for(int i=0;i<2;i++)
            {
                var room=new GameObject(i==0?"A / Number case":"B / Color case").transform;
                room.SetParent(booths,false);
                room.position=new Vector3(90+i*10,0,0);
                Color color=i==0?new Color(.18f,.85f,.84f):new Color(1,.52f,.14f);
                var accent=Glow(color);
                Transform Box(Vector3 p,Vector3 size,Material mat,bool solid=false)
                {
                    var o=GameObject.CreatePrimitive(PrimitiveType.Cube);
                    o.transform.SetParent(room,false);o.transform.localPosition=p;o.transform.localScale=size;
                    o.GetComponent<Renderer>().sharedMaterial=mat;o.GetComponent<Collider>().enabled=solid;
                    return o.transform;
                }
                Light Lamp(Vector3 p,Color tint,float intensity,float radius)
                {
                    var l=new GameObject("Practical").AddComponent<Light>();l.transform.SetParent(room,false);
                    l.transform.localPosition=p;l.color=tint;l.range=radius;l.intensity=intensity;
                    return l;
                }
                void Asset(string key,Vector3 p,Vector3 size)
                {
                    var model=Instantiate(Resources.Load<GameObject>("Booth_"+key),room,false);
                    var parts=model.GetComponentsInChildren<Renderer>();
                    var b=parts[0].bounds;
                    foreach(var r in parts){b.Encapsulate(r.bounds);r.sharedMaterial=iron;}
                    var s=new Vector3(size.x/b.size.x,size.y/b.size.y,size.z/b.size.z);
                    model.transform.localScale=Vector3.Scale(model.transform.localScale,s);
                    model.transform.position=room.position+p-Vector3.Scale(b.center-model.transform.position,s);
                    model.transform.RotateAround(room.position+p,Vector3.up,180);
                    var stop=room.gameObject.AddComponent<BoxCollider>();stop.center=p;stop.size=size;
                }
                void Sign(string text,Vector3 p,float scale,Color tint)
                {
                    var label=new GameObject("Stencil").AddComponent<TextMesh>();
                    label.transform.SetParent(room,false);label.transform.localPosition=p;
                    label.fontSize=80;label.characterSize=scale;label.anchor=TextAnchor.MiddleCenter;
                    label.color=tint;label.text=text;
                    label.gameObject.AddComponent<MultiEscapeWorldText>();
                }
                Box(new Vector3(0,-.1f,0),new Vector3(8,.2f,8),dark,true);
                Box(new Vector3(0,4.1f,0),new Vector3(8,.2f,8),iron,true);
                for(int x=-4;x<4;x++)for(int z=-4;z<4;z++)
                    Box(new Vector3(x+.5f,0,z+.5f),new Vector3(.986f,.018f,.986f),iron);
                foreach(int side in new[]{-1,1}){
                    Box(new Vector3(0,2,side*4),new Vector3(8,4,.16f),enamel,true);
                    Box(new Vector3(side*4,2,0),new Vector3(.16f,4,8),enamel,true);
                    for(int k=-3;k<=3;k++){
                        Box(new Vector3(k,2,side*3.9f),new Vector3(.044f,4,.05f),iron);
                        Box(new Vector3(side*3.9f,2,k),new Vector3(.08f,4,.11f),iron);
                        Box(new Vector3(0,3.92f,k),new Vector3(7.9f,.14f,.12f),dark);
                    }
                    Box(new Vector3(side*3.84f,.52f,0),new Vector3(.12f,1.04f,8),dark);
                    Box(new Vector3(side*3.75f,1.09f,0),new Vector3(.08f,.065f,8),accent);
                    Box(new Vector3(side*1.47f,.013f,0),new Vector3(.072f,.006f,7.8f),brass);
                    Box(new Vector3(side*1.6f,3.72f,.45f),new Vector3(.56f,.13f,3.3f),dark);
                    for(int n=-1;n<=1;n++)Box(new Vector3(side*1.6f+n*.14f,3.64f,.45f),new Vector3(.08f,.04f,3.1f),white);
                    Lamp(new Vector3(side*1.6f,3.18f,.45f),new Color(.73f,.87f,1),1.8f,6);
                    for(int n=0;n<3;n++){
                        var pipe=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                        pipe.transform.SetParent(room,false);pipe.transform.localPosition=new Vector3(side*3.57f,3.24f+n*.23f,0);
                        pipe.transform.localRotation=Quaternion.Euler(90,0,0);pipe.transform.localScale=new Vector3(.16f,4,.16f);
                        pipe.GetComponent<Renderer>().sharedMaterial=n==1?brass:dark;
                    }
                }
                Box(new Vector3(-1.44f,1.55f,3.78f),new Vector3(2.68f,3.1f,.22f),dark);
                Asset("door",new Vector3(-1.44f,1.46f,3.52f),new Vector3(2.29f,2.9f,.42f));
                // Keep the prop to the left of the right-hand puzzle overlay.
                Box(new Vector3(-.92f,.42f,-.44f),new Vector3(1.44f,.84f,1.02f),dark,true);
                Box(new Vector3(-.92f,.86f,-.44f),new Vector3(1.48f,.04f,1.06f),iron,true);
                EvidenceModel(room,i==0?"NumberCase":"ColorCase",new Vector3(-.92f,1.13f,-.44f),new Vector3(1.18f,.5f,.74f));
                var stopCase=room.gameObject.AddComponent<BoxCollider>();
                stopCase.center=new Vector3(-.92f,1.13f,-.44f);stopCase.size=new Vector3(1.18f,.5f,.74f);
                Box(new Vector3(-.92f,1.23f,-.825f),new Vector3(.57f,.04f,.04f),dark);
                notes[i]=EvidenceModel(room,"CluePaper",Vector3.zero,new Vector3(.42f,.014f,.52f));
                Lamp(new Vector3(-.95f,2.22f,-1.15f),new Color(1,.88f,.7f),1.25f,2.5f);
                Asset("console",new Vector3(1.5f,.84f,2.18f),new Vector3(1.94f,1.68f,1.05f));
                Box(new Vector3(1.48f,2.31f,3.76f),new Vector3(2.52f,1.82f,.17f),dark);
                Sign(i==0?"A":"B",new Vector3(1.48f,2.63f,3.65f),.132f,color);
                Sign(i==0?"01   /   NUMBERS":"02   /   COLORS",new Vector3(1.48f,1.99f,3.65f),.038f,Color.white);
                Sign("QUARANTINE    //    04",new Vector3(-1.44f,3.44f,3.71f),.039f,Color.white);
                for(int n=0;n<12;n++){
                    Box(new Vector3(-2.61f+n*.21f,.018f,2.98f),new Vector3(.1f,.009f,.4f),brass).localRotation=Quaternion.Euler(0,31,0);
                    Box(new Vector3(.46f+n*.18f,3.13f,3.65f),new Vector3(.12f,.035f,.03f),accent);
                }
                Lamp(new Vector3(1.38f,1.99f,1.4f),color,1.45f,3.6f);
                Lamp(new Vector3(-2.9f,2.25f,2.02f),new Color(1,.71f,.44f),1.7f,4.5f);
                // Independent lamps and painted service markings remain readable in both booths.
                Box(new Vector3(-1.44f,3.13f,3.39f),new Vector3(.82f,.11f,.13f),fire);
                Box(new Vector3(1.5f,1.235f,1.83f),new Vector3(.72f,.39f,.04f),dark);
                for(int j=0;j<15;j++){
                    float v=.055f+.19f*Mathf.Pow(Mathf.Abs(Mathf.Sin(j*1.4f)),5);
                    Box(new Vector3(1.21f+j*.041f,1.23f,1.802f),new Vector3(.019f,v,.01f),accent);
                }
                for(int j=0;j<7;j++){
                    Box(new Vector3(.91f+j*.18f,.857f,1.68f),new Vector3(.095f,.024f,.084f),j%3==0?fire:accent);
                    foreach(int side in new[]{-1,1}){
                        Box(new Vector3(side*3.76f,2.1f+j*.087f,1.8f),new Vector3(.14f,.048f,2.02f),dark);
                        Box(new Vector3(side*3.78f,.6f,j-3),new Vector3(.13f,1.2f,.12f),iron);
                    }
                }
                for(int j=0;j<3;j++){
                    Box(new Vector3(-3.42f+j*.16f,1.9f,3.49f),new Vector3(.105f,3.8f,.15f),j==1?brass:dark);
                    Box(new Vector3(-3.25f,.62f+j*1.23f,3.43f),new Vector3(.61f,.095f,.22f),iron);
                }
                Lamp(new Vector3(-.45f,1.74f,2.35f),new Color(1,.52f,.23f),2.2f,3.8f);
                alarms[i]=Lamp(new Vector3(-1.4f,2.9f,2.4f),new Color(1,.08f,.015f),.18f,6);
                cuts[i]=Box(Vector3.zero,Vector3.one,fire);
                sparks[i]=new GameObject("Breach sparks").transform;sparks[i].SetParent(room,false);
                for(int n=0;n<21;n++){
                    var spark=Box(Vector3.zero,new Vector3(.012f,.062f,.01f),fire);
                    spark.SetParent(sparks[i],false);spark.localRotation=Quaternion.Euler(0,0,n*37);
                }
            }
        }
    }
}
