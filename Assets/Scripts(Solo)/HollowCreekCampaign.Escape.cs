using UnityEngine;
using System.Collections.Generic;

namespace HollowCreek
{
    public sealed partial class HollowCreekCampaign
    {
        // The two floor plans share an isolated coordinate frame. South is -Z.
        static readonly Vector3 Origin = new Vector3(-140,0,-120);
        Transform escape;
        bool duct, falling, burst, sealedRoom, slidingUnder;
        float remaining, shutterTime, secondTime, slideUntil;
        GameObject breakPanel;
        Light ventLight;
        GameObject rack, debris, doorA, doorB, block, leak;
        readonly List<Light> practicals = new List<Light>();
        readonly Queue<Vector3> trail = new Queue<Vector3>();
        Vector3 lastTrail;
        int ambushMask;
        readonly Dictionary<Color,Material> coatings = new Dictionary<Color,Material>();
        Material Finish(Color color)
        {
            if(coatings.TryGetValue(color,out var m))return m;
            m=new Material(Resources.Load<Material>("D9/Sleeve"));
            m.mainTexture=null;
            m.color=color;
            m.SetFloat("_Metallic",.38f);
            m.SetFloat("_Glossiness",.31f);
            if(color.maxColorComponent>.85f){
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor",color*.425f);
            }
            escape.gameObject.AddComponent<PropMaterialLifetime>().owned=m;
            return coatings[color]=m;
        }
        static readonly Color Signal=new Color(.17f,1,.74f), Alarm=new Color(1,.19f,.035f);
        GameObject Box(string name,Vector3 p,Vector3 size,Color color,bool solid=true)
        {
            var o=GameObject.CreatePrimitive(PrimitiveType.Cube);
            o.name=name;o.transform.SetParent(escape,false);o.transform.localPosition=p;
            o.transform.localScale=size;o.GetComponent<Collider>().enabled=solid;
            o.GetComponent<Renderer>().sharedMaterial=Finish(color);
            return o;
        }
        GameObject Equipment(string key,Vector3 p,Vector3 size,float yaw=0)
        {
            var holder=new GameObject(key);
            holder.transform.SetParent(escape,false);
            var model=ReviewedProps.Create(key,holder.transform);
            if(model){
                model.transform.Rotate(Vector3.up,yaw,Space.World);
                var parts=model.GetComponentsInChildren<Renderer>();
                var bounds=parts[0].bounds;
                foreach(var r in parts)bounds.Encapsulate(r.bounds);
                model.transform.position+=holder.transform.position-bounds.center;
            }else{
                var proxy=Box(key,Vector3.zero,Vector3.one,Color.gray,false);
                proxy.transform.SetParent(holder.transform,false);
            }
            var b=holder.GetComponentsInChildren<Renderer>();
            var box=b[0].bounds;
            foreach(var r in b)box.Encapsulate(r.bounds);
            holder.transform.localScale=new Vector3(size.x/box.size.x,size.y/box.size.y,size.z/box.size.z);
            holder.transform.localPosition=p;
            holder.AddComponent<BoxCollider>().size=box.size;
            return holder;
        }
        void Beacon(Vector3 p,Color color,float range)
        {
            var light=new GameObject("Service lamp").AddComponent<Light>();
            light.transform.SetParent(escape,false);light.transform.localPosition=p;
            light.color=color;light.range=range;light.intensity=duct?.725f:1.35f;
            practicals.Add(light);
        }
        void Target(Vector3 p,Interaction action,string label)
        {
            var grate=Box(label,p,new Vector3(.23f,1.45f,1.65f),new Color(.13f,.23f,.21f));
            var t=grate.AddComponent<HollowCreekTarget>();
            t.interaction=action;t.campaign=this;t.label=label;
            for(int i=-5;i<=5;i++)Box("Louvre",p+new Vector3(-.13f,i*.115f,0),new Vector3(.045f,.045f,1.52f),i==5?Signal:Color.black,false);
            Beacon(p+Vector3.left*.8f,Signal,3);
            if(action==Interaction.Vent)ventLight=practicals[practicals.Count-1];
        }
        void BuildEscape(bool vent)
        {
            duct=vent;
            escape=Instantiate(Resources.Load<GameObject>(vent?"D9/EscapeDuct":"D9/EscapeLab")).transform;
            escape.position=Origin;
            foreach(var r in escape.GetComponentsInChildren<MeshRenderer>()){
                var key=r.name.Split('.')[0];
                r.sharedMaterial=Finish(key switch{
                    "Deck"=>new Color(.31f,.34f,.34f),"Shell"=>vent?new Color(.36f,.43f,.45f):new Color(.48f,.53f,.47f),
                    "Rails"=>new Color(.12f,.15f,.16f),"Guide"=>Signal,"Lamp"=>new Color(.91f,.95f,1),
                    _=>new Color(.21f,.25f,.25f)});
                if(key=="Deck"||key=="Shell"||key=="Lid")r.gameObject.AddComponent<MeshCollider>();
            }
            if(vent){
                doorA=Equipment("BlastShutter",new Vector3(31,2.5f,0),new Vector3(.21f,1.65f,2),90);
                doorB=Equipment("BlastShutter",new Vector3(59,-1.5f,-36),new Vector3(.21f,1.65f,2),90);
                Target(new Vector3(58.6f,-3.15f,-50),Interaction.Exit,"출구 덮개 밀기");
                foreach(var p in new[]{new Vector3(26,1.3f,0),new Vector3(26,1.3f,-12),new Vector3(40,1.3f,-20),new Vector3(10,-2.7f,-12),new Vector3(10,-2.7f,-36),new Vector3(40,-2.7f,-36),new Vector3(54,-2.7f,-36),new Vector3(54,-2.7f,-48)})Beacon(p,Signal,5);
            }else{
                Equipment("LabCabinet",new Vector3(12,1.72f,.88f),new Vector3(2.1f,3.44f,2.19f),-90);
                Equipment("LabAnalyzer",new Vector3(18,1.64f,-.88f),new Vector3(2.2f,3.28f,2.19f),-90);
                rack=Equipment("LabCabinet",new Vector3(25,1.38f,1.4f),new Vector3(2.3f,2.76f,1));
                debris=Equipment("BrokenSlab",new Vector3(31,4.9f,-.8f),new Vector3(1.65f,1.8f,2.35f));
                block=Equipment("BrokenSlab",new Vector3(53,6.5f,0),new Vector3(2.9f,4.4f,4.1f));
                Equipment("BrokenSlab",new Vector3(48,2.99f,-22),new Vector3(4,3,2.2f));
                foreach(int side in new[]{-1,1}){
                    Box("Buckled girder",new Vector3(48+side*1.78f,1.95f,-22),new Vector3(.29f,4,.45f),Color.gray)
                        .transform.localRotation=Quaternion.Euler(0,0,side*7);
                    for(int j=0;j<3;j++)
                        Box("Warning stripe",new Vector3(48+side*1.81f,1.85f+j*.21f,-21.74f),new Vector3(.27f,.065f,.035f),Alarm,false);
                }
                Box("Broken lintel",new Vector3(48,1.58f,-21.05f),new Vector3(4,.15f,.23f),Color.gray);
                // The Blender shell has a four metre opening on the left at x=40.
                var shell=new Color(.48f,.53f,.47f);
                Box("Service cavity",new Vector3(40,2.15f,2.5f),new Vector3(4.2f,4.3f,.2f),Color.black);
                Box("Sill",new Vector3(40,.54f,1.86f),new Vector3(4,1.08f,.16f),shell);
                Box("Header",new Vector3(40,3.9f,1.86f),new Vector3(4,.8f,.16f),shell);
                breakPanel=Box("Pressure panel",new Vector3(40,2.29f,1.86f),new Vector3(4,2.42f,.16f),shell);
                foreach(int side in new[]{-1,1})
                    Box("Channel",new Vector3(40+side*1.96f,2.1f,2.1f),new Vector3(.1f,4.3f,.8f),Color.gray);
                Box("Hot pipe",new Vector3(41,4.07f,0),new Vector3(.23f,.23f,4),Color.gray,false);
                leak=new GameObject("Ruptured supply");leak.transform.SetParent(escape,false);
                leak.transform.localPosition=new Vector3(40,3.4f,1.65f);
                var spray=leak.AddComponent<ParticleSystem>();
                var main=spray.main;main.startSize=.083f;main.startSpeed=5;main.startLifetime=.78f;main.gravityModifier=.4f;
                var emission=spray.emission;emission.rateOverTime=820;
                var droplets=spray.GetComponent<ParticleSystemRenderer>();
                droplets.renderMode=ParticleSystemRenderMode.Mesh;
                droplets.mesh=Resources.GetBuiltinResource<Mesh>("Sphere.fbx");
                droplets.sharedMaterial=Finish(new Color(.43f,.71f,.87f));
                leak.transform.localRotation=Quaternion.Euler(122,0,0);leak.SetActive(false);
                for(int x=0;x<=48;x+=6)Beacon(new Vector3(x,3,0),x==42?Alarm:new Color(.62f,.85f,1),8);
                Beacon(new Vector3(55,3,0),new Color(.62f,.85f,1),8);
                Beacon(new Vector3(62,3,0),Signal,9);
                for(int z=6;z<=36;z+=6)Beacon(new Vector3(48,3,-z),Alarm,8);
                Target(new Vector3(57.6f,.85f,-50),Interaction.Vent,"환풍구 진입");
                Equipment("BrokenSlab",new Vector3(45,1.5f,-46),new Vector3(6,3,2));
            }
        }
        void StartEscape(bool vent)
        {
            if(!escape)BuildEscape(vent);
            slideUntil=0;
            Rules.stage=vent?Stage.Vent:Stage.Chase;
            player.SetThirdPerson(false);
            player.SetCrawling(vent);
            player.GetComponent<CharacterController>().stepOffset=.27f;
            player.GetComponent<CharacterController>().slopeLimit=42;
            player.Teleport(Origin+new Vector3(0,vent?.07f:-1.94f,0),Quaternion.Euler(0,90,0));
            lastTrail=player.transform.position;trail.Clear();trail.Enqueue(lastTrail);
            monster.localScale=monsterRestScale*(vent?.45f:1);
            monster.position=lastTrail+Vector3.left*9;monster.gameObject.SetActive(true);
            Busy=false;player.InputBlocked=false;hud.Capture(true);
            Say(vent?"셔터를 피해 아래로 내려가세요. 초록 불빛이 출구입니다.":"달리세요! 무너진 통로 앞에서 Ctrl 또는 C로 슬라이딩",4);
        }
        void Shutter(GameObject panel,ref float time,bool trigger,float floor)
        {
            if(!trigger&&time==0)return;
            if(time==0)Impact(.4f);
            time+=Time.deltaTime;
            var p=panel.transform.localPosition;
            p.y=floor+.825f+1.68f*(1-Mathf.Clamp01(time/.32f));
            panel.transform.localPosition=p;
        }
        void Surprise(int bit,bool trigger,Vector3 at)
        {
            if(!trigger||(ambushMask&bit)!=0)return;
            ambushMask|=bit;monster.position=Origin+at;
            trail.Clear();lastTrail=player.transform.position;trail.Enqueue(lastTrail);
            Impact(.7f);Say("앞이 막혔다! 방향을 바꿔!",1.4f);
        }
        void EscapeTick()
        {
            var p=player.transform.position-Origin;
            float dt=Time.deltaTime;
            if(duct){
                Shutter(doorA,ref shutterTime,p.x>20,0);
                Shutter(doorB,ref secondTime,p.z<-33&&p.x>47,-4);
                Surprise(1,p.x>34&&Mathf.Abs(p.z+20)<1.2f,new Vector3(46,0,-20));
                Surprise(2,p.x<15&&Mathf.Abs(p.z+12)<1.2f,new Vector3(10,-4,-8));
                Surprise(4,p.x<16&&Mathf.Abs(p.z+36)<1.2f,new Vector3(6,-4,-36));
            }else{
                if(p.x>18&&!falling){falling=true;Impact();StartCoroutine(Collapse());}
                if(p.x>35&&!burst){
                    burst=true;Impact();
                    StartCoroutine(FlashPipe());
                }
                if(p.x>44&&!sealedRoom){
                    sealedRoom=true;StartCoroutine(CaveIn());
                }
                if(p.z<-12&&p.z>-24){
                    if(Input.GetKey(KeyCode.LeftControl)||Input.GetKey(KeyCode.C)){
                        if(!slidingUnder){slidingUnder=true;player.SetCrawling(true);hud.Subtitle("");}
                        slideUntil=Time.time+1.2f;
                    }else if(!slidingUnder){hud.Subtitle("CTRL / C  슬라이딩");subtitleUntil=Time.time+.2f;}
                }
                if(slidingUnder && p.z>-24 && p.z<-16)
                    player.GetComponent<CharacterController>().Move(Vector3.back*(2.1f*dt));
                if(slidingUnder && (p.z<-24||p.z>-20) && Time.time>slideUntil){player.SetCrawling(false);slidingUnder=false;}
                if(p.z<-35){
                    Rules.Seal();ventReady=true;remaining=15;Impact();
                    FestivalView.EmergencyReserve();
                    foreach(var l in practicals)l.enabled=false;
                    ventLight.enabled=true;ventLight.intensity=.58f;ventLight.range=4.8f;
                    foreach(var r in escape.GetComponentsInChildren<MeshRenderer>())
                        if(r.name.StartsWith("Guide")||r.name.StartsWith("Lamp"))r.enabled=false;
                    foreach(var l in FindObjectsByType<Light>(FindObjectsSortMode.None))
                        if(l.type==LightType.Directional && l.enabled){sunlights.Add(l);l.enabled=false;}
                    oldFog=RenderSettings.fogColor;
                    RenderSettings.fogColor=Color.black;
                    oldMode=RenderSettings.ambientMode;
                    oldAmbient=RenderSettings.ambientLight;
                    RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;
                    oldIntensity=RenderSettings.ambientIntensity;
                    oldReflection=RenderSettings.reflectionIntensity;
                    blackout=true; RenderSettings.ambientLight=Color.black;
                    RenderSettings.ambientIntensity=0;RenderSettings.reflectionIntensity=0;
                    monster.gameObject.SetActive(false);
                    Equipment("BlastShutter",new Vector3(48,2,-34),new Vector3(4,4,.2f));
                    Say("정전이다. 환풍구를 찾아라!",3);return;
                }
            }
            var foot=player.transform.position;
            if(Vector3.Distance(lastTrail,foot)>.45f){lastTrail=foot;trail.Enqueue(foot);}
            var goal=trail.Count>0?trail.Peek():foot;
            var delta=goal-monster.position;
            if(delta.sqrMagnitude>.001f)monster.rotation=Quaternion.LookRotation(delta);
            monster.position=Vector3.MoveTowards(monster.position,goal,dt*(duct?3.48f:3.45f));
            if(trail.Count>0 && (monster.position-goal).sqrMagnitude<.01f)trail.Dequeue();
            PursuerDistance=Vector3.Distance(monster.position,foot);
            if(PursuerDistance<1.05f)Die();
        }
        System.Collections.IEnumerator Collapse()
        {
            for(float t=0;t<1;t+=Time.deltaTime){
                rack.transform.localRotation=Quaternion.Euler(-74*t*t,0,0);
                rack.transform.localPosition=new Vector3(25,1.38f-.54f*t,1.4f-.85f*t);
                debris.transform.localPosition=new Vector3(31,4.9f-4*t*t,-.8f);
                yield return null;
            }
        }
        readonly List<Light> sunlights=new List<Light>();
        Color oldAmbient,oldFog;
        UnityEngine.Rendering.AmbientMode oldMode;
        float oldIntensity,oldReflection;
        bool blackout;
        void RestoreLighting(){
            if(!blackout)return;
            blackout=false;
            foreach(var l in sunlights)if(l)l.enabled=true;
            sunlights.Clear();
            RenderSettings.fogColor=oldFog;
            RenderSettings.ambientLight=oldAmbient;
            RenderSettings.ambientMode=oldMode;
            RenderSettings.ambientIntensity=oldIntensity;
            RenderSettings.reflectionIntensity=oldReflection;
        }
        public float Urgency=>blackout && Rules.stage==Stage.Sealed?Mathf.Clamp01(1-remaining/10):0;
        void OnGUI(){
            if(!blackout || Rules.stage!=Stage.Sealed || hud.Paused)return;
            var before=GUI.color;
            GUI.color=new Color(.85f,0,0,Urgency*(.24f+.04f*Mathf.Sin(Time.time*10)));
            GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height),Texture2D.whiteTexture);
            GUI.color=remaining<=10?new Color(1,.09f,.055f):Color.white;
            var style=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,fontSize=Mathf.Max(28,Screen.height/17),fontStyle=FontStyle.Bold};
            GUI.Label(new Rect(0,remaining<=10?Screen.height*.5f-style.fontSize:12,Screen.width,style.fontSize*2),"00:"+Mathf.CeilToInt(Mathf.Max(0,remaining)).ToString("00"),style);
            GUI.color=before;
        }
        System.Collections.IEnumerator CaveIn(){
            // Seal the straight corridor beyond the south turn.
            for(float t=0;t<1;t+=Time.deltaTime*1.6f){
                block.transform.localPosition=new Vector3(53,6.5f-4.3f*t*t,0);
                yield return null;
            }
            block.transform.localPosition=new Vector3(53,2.2f,0);Impact();
        }
        System.Collections.IEnumerator FlashPipe()
        {
            if(atmosphere)atmosphere.Blast();
            var l=practicals[7];
            l.transform.localPosition=new Vector3(40,2.4f,1.1f);l.intensity=55;
            breakPanel.GetComponent<Renderer>().enabled=false;
            var fragments=new Transform[28];
            for(int i=0;i<fragments.Length;i++){
                var origin=new Vector3(38.3f+(i%7)*.565f,1.38f+i/7*.6f,1.8f);
                fragments[i]=Box("Spall",origin,new Vector3(.55f,.58f,.14f),new Color(.44f,.46f,.42f),false).transform;
            }
            var sparks=Instantiate(leak,escape);
            sparks.SetActive(true);
            var ps=sparks.GetComponent<ParticleSystem>();
            ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=ps.main;main.loop=false;main.startSpeed=11;main.startLifetime=.55f;
            var emission=ps.emission;emission.enabled=false;
            var shape=ps.shape;shape.angle=68;
            ps.GetComponent<Renderer>().sharedMaterial=Finish(new Color(1,.38f,.06f));
            ps.Emit(240);Destroy(sparks,1);
            for(float t=0;t<1.1f;t+=Time.deltaTime){
                l.intensity=1.35f+54*Mathf.Exp(-t*18);
                if(t>.37f && !leak.activeSelf)leak.SetActive(true);
                for(int i=0;i<fragments.Length;i++){
                    var shard=fragments[i];
                    float h=1.38f+i/7*.6f+t*(i%4)-9*t*t;
                    if(h<=.095f)continue;
                    shard.localPosition=new Vector3(38.3f+(i%7)*.565f+t*Mathf.Sin(i),h,1.8f-t*(1.7f+i%5*.52f));
                    shard.localRotation=Quaternion.Euler(420*t,130*i*t,190*t);
                }
                yield return null;
            }
            foreach(var shard in fragments)Destroy(shard.gameObject);
        }
    }
}
