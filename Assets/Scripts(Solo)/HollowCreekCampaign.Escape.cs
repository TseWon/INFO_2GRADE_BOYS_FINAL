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
        [SerializeField] GameObject pipeWater, pipeSplash, pipeBurst;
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
            light.color=color;light.range=range;light.intensity=duct?.54f:1.35f;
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
        readonly List<(Light lamp, AudioSource horn, Renderer dome)> bendAlarms=new();
        Material warningOn,warningOff;

        AudioSource score,surge;
        bool sprinting;
        void InitVentMusic()
        {
            AudioSource Track(string name){
                var track=escape.gameObject.AddComponent<AudioSource>();
                track.clip=Resources.Load<AudioClip>("D9/"+name);
                track.loop=true;
                track.playOnAwake=false;
                track.spatialBlend=0;
                track.volume=0;
                return track;
            }
            score=Track("DuctPulse");
            surge=Track("DuctSurge");
        }
        void MixVentMusic()
        {
            if(!score || !surge)return;
            if(hud.Paused){score.Pause();surge.Pause();return;}
            score.UnPause();surge.UnPause();
            bool running=Rules.stage==Stage.Vent && !Busy;
            float duck=1;
            foreach(var alarm in bendAlarms)
                if(alarm.lamp.enabled)duck=Mathf.Min(duck,1-.68f*alarm.horn.volume);
            score.volume=Mathf.MoveTowards(score.volume,running&&!sprinting?.27f*duck:0,Time.deltaTime*(sprinting?2.2f:.85f));
            surge.volume=Mathf.MoveTowards(surge.volume,running&&sprinting?.39f*duck:0,Time.deltaTime*(running?4f:1.3f));
            if(!running && score.volume==0 && surge.volume==0){
                if(score.isPlaying)score.Stop();
                if(surge.isPlaying)surge.Stop();
            }
        }

        void InstallBendAlarms()
        {
            warningOn=Finish(new Color(1,.045f,.01f));
            warningOff=Finish(new Color(.22f,.025f,.019f));
            var clip=Resources.Load<AudioClip>("D9/BendAlarm");
            foreach(var at in new[]{
                new Vector3(26,1.52f,0),new Vector3(26,1.52f,-12),
                new Vector3(10,-2.48f,-12),new Vector3(10,-2.48f,-36),
                new Vector3(54,-2.48f,-36),new Vector3(54,-2.48f,-50)}){
                Renderer Part(PrimitiveType shape,Vector3 offset,Vector3 size,Material mat){
                    var part=GameObject.CreatePrimitive(shape);
                    part.name="Emergency beacon";
                    part.transform.SetParent(escape,false);
                    part.transform.localPosition=at+offset;
                    part.transform.localScale=size;
                    part.GetComponent<Collider>().enabled=false;
                    var r=part.GetComponent<Renderer>();r.sharedMaterial=mat;return r;
                }
                var steel=Finish(new Color(.095f,.08f,.075f));
                Part(PrimitiveType.Cylinder,Vector3.up*.087f,new Vector3(.32f,.039f,.32f),steel);
                var dome=Part(PrimitiveType.Sphere,Vector3.zero,new Vector3(.234f,.206f,.234f),warningOff);
                Part(PrimitiveType.Cylinder,Vector3.down*.05f,new Vector3(.231f,.009f,.231f),steel);
                var lamp=new GameObject("Rotary alarm spill").AddComponent<Light>();
                lamp.transform.SetParent(escape,false);lamp.transform.localPosition=at+Vector3.down*.165f;
                lamp.color=new Color(1,.047f,.012f);lamp.range=5.3f;lamp.enabled=false;
                var horn=lamp.gameObject.AddComponent<AudioSource>();
                horn.playOnAwake=false;horn.loop=true;horn.clip=clip;
                horn.spatialBlend=.85f;horn.dopplerLevel=0;
                horn.rolloffMode=AudioRolloffMode.Linear;horn.minDistance=2;horn.maxDistance=10;
                bendAlarms.Add((lamp,horn,dome));
            }
        }

        void UpdateBendAlarms()
        {
            foreach(var (lamp,horn,dome) in bendAlarms){
                if(!lamp)continue;
                if(hud.Paused){horn.Pause();continue;}
                float distance=Vector3.Distance(player.viewCamera.transform.position,lamp.transform.position);
                if(Rules.stage!=Stage.Vent || Busy || distance>=10){
                    if(lamp.enabled){horn.Stop();lamp.enabled=false;dome.sharedMaterial=warningOff;}
                    continue;
                }
                if(!lamp.enabled){
                    lamp.enabled=true;
                    if(horn.clip)horn.Play();
                }else horn.UnPause();
                float wave=.5f+.5f*Mathf.Cos(horn.time*2*Mathf.PI);
                float near=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(4,10,distance));
                lamp.intensity=(.32f+3.5f*wave*wave)*near;
                dome.sharedMaterial=wave>.45f?warningOn:warningOff;
                horn.volume=.43f*near;
            }
        }

        void BuildEscape(bool vent)
        {
            duct=vent;
            escape=Instantiate(Resources.Load<GameObject>(vent?"D9/EscapeDuct":"D9/EscapePumpLab")).transform;
            escape.position=Origin;
            foreach(var r in escape.GetComponentsInChildren<MeshRenderer>()){
                var key=r.name.Split('.')[0];
                r.sharedMaterial=Finish(key switch{
                    "Rust"=>new Color(.42f,.17f,.08f),"Tank"=>new Color(.17f,.25f,.28f),
                    "Deck" when vent=>new Color(.046f,.043f,.046f), "Lid" when vent=>new Color(.17f,.17f,.18f),
                    "Guide" when vent=>new Color(.1f,.47f,.33f),"Deck"=>new Color(.31f,.34f,.34f),"Shell"=>vent?new Color(.26f,.265f,.28f):new Color(.48f,.53f,.47f),
                    "Rails"=>new Color(.12f,.15f,.16f),"Guide"=>Signal,"Lamp"=>new Color(.91f,.95f,1),
                    _=>new Color(.21f,.25f,.25f)});
                if(key=="Deck"||key=="Shell"||key=="Lid"){
                    var collider=r.GetComponent<MeshCollider>();
                    if(!collider)collider=r.gameObject.AddComponent<MeshCollider>();
                    collider.sharedMesh=r.GetComponent<MeshFilter>().sharedMesh;
                }
            }
            if(vent){
                Chevron(25.8f,0,180,Signal);Chevron(26,-11.9f,-90,Signal);
                Chevron(24,-12,-90,Signal);Chevron(10.2f,-12,180,Signal,-4);
                Chevron(10,-35.9f,90,Signal,-4);Chevron(14,-36,90,Signal,-4);
                Chevron(40,-36,90,Signal,-4);Chevron(54,-36,180,Signal,-4);
                Chevron(54,-49.6f,90,Signal,-4);
                InstallBendAlarms();
                exitTrip=BuildTrip(new Vector3(58.31f,-3.17f,-50),-90);
                InitVentMusic();
                for(int i=0;i<2;i++){
                    float x=i==0?26:54,y=i==0?0:-4,z=i==0?0:-36;
                    Beacon(new Vector3(x+.7f,y+1.25f,z+.5f),Alarm,3.8f);
                    for(int side=-1;side<=1;side+=2){
                        Box("Hatch rail",new Vector3(x+1.34f,y+.82f,z+side*.93f),new Vector3(.2f,1.64f,.09f),Color.gray,false);
                        for(int j=0;j<5;j++)
                            Box("Hazard tabs",new Vector3(x+1.23f,y+.13f+j*.31f,z+side*.93f),new Vector3(.03f,.11f,.09f),Alarm,false);
                    }
                }
                doorA=Equipment("BlastShutter",new Vector3(27.34f,2.5f,0),new Vector3(.21f,1.65f,2),90);
                doorB=Equipment("BlastShutter",new Vector3(55.34f,-1.5f,-36),new Vector3(.21f,1.65f,2),90);
                Box("Exit bulkhead",new Vector3(58.6f,-3.15f,-50),new Vector3(.23f,1.67f,2),new Color(.13f,.18f,.2f));
                Beacon(new Vector3(57.7f,-2.68f,-50),Signal,2.5f);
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
                PreparePipeLeak();
                for(int x=0;x<=48;x+=6)Beacon(new Vector3(x,3,0),x==42?Alarm:new Color(.62f,.85f,1),8);
                Beacon(new Vector3(55,3,0),new Color(.62f,.85f,1),8);
                Beacon(new Vector3(62,3,0),Signal,9);
                for(int z=6;z<=36;z+=6)Beacon(new Vector3(48,3,-z),Alarm,8);
                BuildPumpWing();
                Equipment("BrokenSlab",new Vector3(45,1.5f,-46),new Vector3(6,3,2));
            }
        }
        GameObject pumpGate, pumpSlab;
        Light gateLamp;
        float gateClock, breachClock, slabClock;
        bool gatePassed, gateBroken, bypass, inPumps, finalRun;
        readonly List<GameObject> gateBars=new List<GameObject>();

        void Chevron(float x,float z,float yaw,Color color,float floor=0){
            var rot=Quaternion.Euler(0,yaw,0);
            for(int side=-1;side<=1;side+=2){
                var bar=Box("Guide turn",new Vector3(x,floor+.018f,z)+rot*new Vector3(side*.31f,0,0),
                    new Vector3(.93f,.018f,.105f),color,false);
                bar.transform.localRotation=rot*Quaternion.Euler(0,side*44,0);
            }
        }
        enum CoolingPhase { Approach, Hide, Search, Quiet, Alarm }
        CoolingPhase cooling;
        GameObject storeDoor, relayDoor, relayHandle;
        Light storeLamp, relayLamp;
        float searchTime, storeOpen, relayOpen;
        bool warned, crossed;
        float shelterSide;
        Light shelfLight;
        public bool SearchingShelf => !shelterCaught && cooling==CoolingPhase.Search && Rules.stage==Stage.Chase;
        public float InspectionWeight => SearchingShelf ?
            Mathf.SmoothStep(0,1,Mathf.InverseLerp(2.6f,3.65f,searchTime))*
            (1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(6.8f,7.65f,searchTime))) : 0;

        // The rig's nose points down local +X in both Run and VentCrawl.
        void FaceTravel(Vector3 travel,float turnRate=0)
        {
            travel.y=0;
            if(travel.sqrMagnitude<.000001f)return;
            var facing=Quaternion.LookRotation(travel)*Quaternion.Euler(0,-90,0);
            monster.rotation=turnRate>0 ? Quaternion.RotateTowards(monster.rotation,facing,turnRate*Time.deltaTime) : facing;
        }
        void InspectShelf(Vector3 m,float dt)
        {
            bool leaving=searchTime>7.65f;
            var stop=new Vector3(64+.27f*shelterSide,0,-148.93f);
            var goal=leaving?new Vector3(64,0,-141):stop;
            var next=Vector3.MoveTowards(m,goal,dt*(leaving?2.7f:3.6f));
            if(!leaving && (next-stop).sqrMagnitude<.01f)
                FaceTravel(new Vector3(shelterSide,0,.085f*Mathf.Sin(searchTime*2.1f)),220);
            else FaceTravel(next-m,360);
            monster.position=Origin+next;
            shelfLight.intensity=InspectionWeight*(2.1f+.14f*Mathf.Sin(searchTime*5));
        }

        const float SweepDuration=11f;
        static readonly Vector3 RelayPoint=new Vector3(99.2f,1.4f,-176);
        string CoolingObjective => cooling switch {
            CoolingPhase.Hide => "보관실 · 양쪽 선반 뒤 초록색 구역에 숨기",
            CoolingPhase.Search => "수색 중 · 녹색등이 켜질 때까지 몸을 숨기세요",
            CoolingPhase.Quiet => "비상 전원실 · 주황색 차단기 작동 [E]",
            CoolingPhase.Alarm => crossed ? "격리문 안쪽까지 달리세요!" : "경보 발생 · 녹색 화살표를 따라 냉각실 탈출",
            _ => "오른쪽으로 꺾어 보관실까지 달리세요"
        };
        void BuildStorageDust()
        {
            var shader = Resources.Load<Shader>("D9/StorageDust");
            if (!shader) return;
            var dust = new Material(shader);
            escape.gameObject.AddComponent<PropMaterialLifetime>().owned = dust;
            void Layer(string label, float rate, float min, float max, Color tint)
            {
                var node = new GameObject(label);
                node.transform.SetParent(escape, false);
                node.transform.localPosition = new Vector3(64,2.35f,-148);
                var ps = node.AddComponent<ParticleSystem>();
                ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                var main = ps.main;
                main.loop = main.prewarm = true;
                main.startSpeed = 0;
                main.startLifetime = new ParticleSystem.MinMaxCurve(8,12);
                main.startColor = tint;
                main.startSize = new ParticleSystem.MinMaxCurve(min,max);
                main.maxParticles = Mathf.CeilToInt(rate*13);
                var shape = ps.shape;
                shape.shapeType = ParticleSystemShapeType.Box;
                shape.scale = new Vector3(19,3.9f,19);
                var emission = ps.emission;
                emission.rateOverTime = rate;
                var flow = ps.velocityOverLifetime;
                flow.enabled = true;
                flow.x = new ParticleSystem.MinMaxCurve(-.065f,.105f);
                flow.y = new ParticleSystem.MinMaxCurve(-.07f,.015f);
                flow.z = new ParticleSystem.MinMaxCurve(-.04f,.06f);
                var fade = ps.colorOverLifetime;
                fade.enabled = true;
                var gradient = new Gradient();
                gradient.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},
                    new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(1,.2f),
                          new GradientAlphaKey(1,.8f),new GradientAlphaKey(0,1)});
                fade.color = gradient;
                var renderer = ps.GetComponent<ParticleSystemRenderer>();
                renderer.sharedMaterial = dust;
                renderer.maxParticleSize = 2;
                ps.Play();
            }
            Layer("Suspended silt", 23, 3.2f, 6.4f, new Color(.51f,.49f,.45f,.035f));
            Layer("Drifting dust", 210, .009f, .038f, new Color(.88f,.82f,.7f,.48f));
        }

        void DressStorage()
        {
            var stock = new System.Collections.Generic.Dictionary<string, GameObject>();
            void Place(string key, float x, float depth, float width, float height, float length,
                       float yaw = 0, float bottom = 0)
            {
                if (!stock.TryGetValue(key, out var prefab))
                    stock[key] = prefab = Resources.Load<GameObject>("D9/Storage/" + key);
                if (!prefab) return;
                var item = Instantiate(prefab, escape, false);
                item.transform.localPosition = new Vector3(x, bottom, -depth);
                item.transform.localRotation = Quaternion.Euler(0, yaw, 0);
                item.transform.localScale = new Vector3(width, height, length);
                if (bottom == 0)
                {
                    var block = item.AddComponent<BoxCollider>();
                    block.center = Vector3.up * .5f;
                    block.size = new Vector3(.96f, 1, .96f);
                }
            }

            // Suspended picking aisle markers, load beams and painted forklift lanes.
            var ochre = new Color(.82f,.52f,.095f);
            var iron = new Color(.15f,.20f,.22f);
            var beam = new Color(.69f,.245f,.068f);
            void Marker(string key, float depth)
            {
                foreach (int sign in new[] { -1, 1 })
                    Box("Hanger", new Vector3(64+sign*1.21f,4,-depth), new Vector3(.045f,.56f,.045f), iron, false);
                Box("Bay sign", new Vector3(64,3.46f,-depth), new Vector3(3.24f,.68f,.09f), iron, false);
                var face = GameObject.CreatePrimitive(PrimitiveType.Quad);
                face.name = key;
                face.transform.SetParent(escape,false);
                face.transform.localPosition = new Vector3(64,3.46f,.05f-depth);
                face.transform.localRotation = Quaternion.Euler(0,180,0);
                face.transform.localScale = new Vector3(3.2f,.64f,1);
                face.GetComponent<Collider>().enabled = false;
                var paint = new Material(Finish(iron));
                paint.mainTexture = Resources.Load<Texture2D>("D9/" + key);
                paint.color = Color.white;
                paint.EnableKeyword("_EMISSION");
                paint.SetTexture("_EmissionMap",paint.mainTexture);
                paint.SetColor("_EmissionColor",Color.white*.42f);
                face.GetComponent<Renderer>().sharedMaterial = paint;
                face.AddComponent<PropMaterialLifetime>().owned = paint;
            }
            Marker("BayInbound",144);
            Marker("BayDispatch",156);
            Beacon(new Vector3(64,3.25f,-141),new Color(1,.76f,.45f),7);
            Beacon(new Vector3(64,3.15f,-153),new Color(.82f,.74f,.6f),6);
            foreach (int side in new[] {-1,1})
            {
                float edge = 64 + side*1.62f;
                Box("Traffic line",new Vector3(edge,.009f,-144.75f),new Vector3(.09f,.008f,11.5f),ochre,false);
                Box("Exit line",new Vector3(edge,.009f,-155.38f),new Vector3(.09f,.008f,4.22f),ochre,false);
                foreach (float depth in new[]{153.32f})
                    Box("Loading boundary",new Vector3(64+side*4.62f,.009f,-depth),new Vector3(6,.008f,.085f),ochre,false);
                foreach (float height in new[]{.2f,1,2.2f,3.2f})
                    Box("Load beam",new Vector3(64+side*5,height,-144.48f),new Vector3(5.7f,.13f,.09f),beam,false);
                foreach (float depth in new[]{144.54f,146.8f})
                    Box("Rack post",new Vector3(64+side*2.15f,1.9f,-depth),new Vector3(.125f,3.8f,.14f),iron,false);
                foreach (float depth in new[]{144.54f,150.4f})
                    Box("Fork guard",new Vector3(64+side*2.15f,.29f,-depth),new Vector3(.32f,.58f,.28f),ochre,true);
            }

            var bins = new[] { "ToolChest", "ArchiveStack", "CanvasBundle", "PartsBin" };
            foreach (int side in new[] { -1, 1 })
            {
                float X(float distance) => 64 + side * distance;
                bool left = side < 0;
                // Inbound pallet bays face the centre aisle. Keep the cross aisle at 152 free.
                Place("CargoRack", X(left ? 5.05f : 3.15f), 141.5f, 4.65f, 3.8f, 1.65f, side * 90);
                if (left)
                {
                    Place("LiftTruck", X(2.96f), 141.45f, 3.75f, 2.65f, 1.57f, 84);
                    Place("PalletPile", X(7.4f), 142.92f, 1.8f, 1.38f, 1.56f, 5);
                    Place("DrumCradle", X(7.5f), 140.2f, 2, 1.65f, 2, -4);
                }
                else
                {
                    Place("TimberFreight", X(5.46f), 140, 2.3f, 1.72f, 1.8f, 2);
                    Place("PalletPile", X(5.48f), 142.38f, 1.94f, 1.62f, 1.7f, -8);
                    Place("CargoRack", X(8.45f), 141.5f, 4.6f, 3.74f, 1.62f, 90);
                }
                for (int row = 0; row < 3; row++)
                for (int col = 0; col < 4; col++)
                {
                    int kind = (col + row + (left ? 0 : 2)) % 4;
                    float y = row == 0 ? 1.07f : row == 1 ? 2.27f : 3.27f;
                    Place(bins[kind], X(3.05f + col * 1.3f), 145.52f, 1.18f,
                          kind == 1 ? .86f : .62f, 1.47f, (col - row) * 2, y);
                }

                // The searcher's head stays visible between the two stacks.
                float slot = X(2.1f);
                foreach (float d in new[] { 148.07f, 149.68f })
                {
                    Place("ArchiveStack", slot, d, .57f, .93f, .53f, side * 90, 1.17f);
                    Place("CanvasBundle", slot, d, .55f, .42f, .49f, side * 90, 2.1f);
                }
                Place("ToolChest", slot, 148.89f, 1.02f, .25f, .51f, side * 90, 1.17f);
                Box("Shelf lip", new Vector3(slot, 2.34f, -148.89f),
                    new Vector3(.5f, .07f, 1.12f), new Color(.16f,.18f,.17f), false);
                Place("PartsBin", slot, 148.89f, 1, .2f, .44f, side * 90, 2.38f);

                // Stagger the loads along the outside and leave the turn at depth 152 clear.
                Place(left ? "PalletWrap" : "DrumCradle", X(7.21f), 148.85f, 2.15f, left ? 2.55f : 1.68f, 2.05f, side * 4);
                Place(left ? "WireCart" : "PalletPile", X(7.16f), 151.15f, 2.1f, left ? 2.05f : 1.26f, 2.03f, -side * 6);
                Place("CanvasBundle", X(7.33f), 153.02f, 1.84f, .83f, 1.11f, side * 5);
                Place("ToolChest", X(4.72f), 153.22f, 2.03f, .92f, .92f, 0);
                Place(left ? "PartsBin" : "ArchiveStack", X(4.26f), 153.21f, .78f, .48f, .71f, side * 8, .92f);
                Place("CanvasBundle", X(5.19f), 153.2f, .87f, .41f, .74f, -side * 4, .92f);
                Place("ArchiveStack", X(4.74f), 147.88f, 1.86f, 1.12f, .86f, 0);
                Place(left ? "ToolChest" : "PartsBin", X(4.93f), 147.88f, 1.36f, .52f, .72f, side * 3, 1.12f);
                Place("SwitchRack", X(9.16f), 148, 2.6f, 3.55f, 1.12f, side * 90);
                Place("CargoRack", X(5), 154.63f, 5.4f, 3.82f, 1.82f, 180);
                Place(left ? "PalletPile" : "TimberFreight", X(8.65f), 154.58f, 1.53f, 1.6f, 1.85f, 178);
                Place("TimberFreight", X(5.45f), 156.79f, 2.56f, 1.65f, 1.78f, 180);
                Place("TimberFreight", X(5.45f), 156.79f, 2.19f, 1.38f, 1.56f, 175, 1.65f);
                Place("SpillKit", X(3), 156.83f, 1, 1.3f, 1, side * 72);
            }
        }

        // Distances from the centre aisle and from the pump wing entrance.
        const float BayInner=2.7f, BayOuter=5.72f, BayFront=148.63f, BayBack=152.43f;
        static bool InsideBay(Vector3 p)
        {
            float x=Mathf.Abs(p.x-64);
            const float edge=.026f; // Include the painted border.
            return x>=BayInner-edge && x<=BayOuter+edge && -p.z>=BayFront-edge && -p.z<=BayBack+edge;
        }

        internal string ShelterHint()
        {
            if(!escape || duct || !finalRun || Rules.stage!=Stage.Chase || Busy)return null;
            var p=player.transform.position-Origin;
            if(cooling==CoolingPhase.Search)
                return $"은신 중   ·   발사 금지   {Mathf.CeilToInt(SweepDuration-searchTime)}초";
            if(cooling==CoolingPhase.Quiet && p.z>-158)return "수색 종료   ·   열린 셔터로 이동하세요";
            if(cooling!=CoolingPhase.Hide)return null;
            if(InsideBay(p))return "은신 완료   ·   총소리를 내지 마세요";
            if(p.z> -150.8f)return "중앙 통로 끝까지 달린 뒤 좌우로 꺾으세요";
            if(p.z< -BayBack)return "뒤쪽의 초록색 바닥 구역으로 돌아가세요";
            return "◀   양쪽 초록색 구역 중 한 곳에 숨으세요   ▶";
        }

        internal bool ShelterDestination(int side,out Vector3 point)
        {
            point=Origin+new Vector3(64+side*(BayInner+BayOuter)*.5f,1.15f,-151.45f);
            return escape && finalRun && !duct && !Busy && Rules.stage==Stage.Chase &&
                cooling==CoolingPhase.Hide && !InsideBay(player.transform.position-Origin);
        }

        void MarkBay(int side)
        {
            float x=64+side*(BayInner+BayOuter)*.5f;
            float z=-(BayFront+BayBack)*.5f;
            Beacon(new Vector3(x,2.9f,z),new Color(.24f,1f,.63f),4.4f);
            practicals[practicals.Count-1].intensity=1.6f;
            foreach(float depth in new[]{BayFront,BayBack})
                Box("Shelter paint",new Vector3(x,.019f,-depth),new Vector3(BayOuter-BayInner,.008f,.16f),BayPaint,false);
            foreach(float offset in new[]{BayInner,BayOuter})
                Box("Shelter paint",new Vector3(64+side*offset,.019f,z),new Vector3(.16f,.008f,BayBack-BayFront),BayPaint,false);
            foreach(float depth in new[]{BayFront,BayBack})
                Box("Shelter tab",new Vector3(64+side*(BayInner+.18f),.026f,-depth),
                    new Vector3(.36f,.008f,.07f),new Color(.18f,.86f,.52f),false);
            Box("Shelf marker",new Vector3(64+side*2.1f,.85f,-150.57f),
                new Vector3(.36f,.12f,.05f),new Color(.18f,.86f,.52f),false);
        }

        static readonly Color BayPaint=new Color(.23f,1f,.57f);

        void BuildCooling()
        {
            cooling=CoolingPhase.Approach;
            searchTime=storeOpen=relayOpen=0;
            warned=crossed=false;
            var blue=new Color(.38f,.61f,.87f);
            var steel=new Color(.18f,.24f,.26f);
            foreach(int z in new[]{128,138,166,175})Beacon(new Vector3(64,3,-z),blue,10);
            MarkBay(-1);
            MarkBay(1);
            Beacon(new Vector3(64,3,-151),Alarm,9);storeLamp=practicals[practicals.Count-1];
            Beacon(new Vector3(64,2,-148),new Color(.98f,.61f,.41f),3.7f);
            shelfLight=practicals[practicals.Count-1];shelfLight.intensity=0;
            storeDoor=Equipment("BlastShutter",new Vector3(64,2.15f,-158),new Vector3(4,4.3f,.25f));
            relayDoor=Equipment("BlastShutter",new Vector3(96,2.15f,-182),new Vector3(4,4.3f,.25f));
            for(int x=72;x<=88;x+=8)Beacon(new Vector3(x,3,-176),blue,9);
            for(int z=188;z<=196;z+=8)Beacon(new Vector3(96,3,-z),Alarm,9);
            Beacon(new Vector3(98,2.6f,-176),Alarm,8);relayLamp=practicals[practicals.Count-1];
            Equipment("LabAnalyzer",new Vector3(96,1.2f,-172),new Vector3(3,2.4f,1.6f));
            Box("Relay cabinet",RelayPoint+Vector3.right*1.05f,new Vector3(1.55f,2.8f,2.6f),steel);
            Box("Relay slot",RelayPoint+Vector3.right*.23f,new Vector3(.13f,1.16f,.6f),Color.black,false);
            relayHandle=Box("Trip lever",RelayPoint+Vector3.down*.32f,new Vector3(.38f,.19f,.77f),Alarm,false);
            for(int i=0;i<4;i++)Box("Relay grille",RelayPoint+new Vector3(.25f,.98f+i*.09f,0),new Vector3(.11f,.043f,1.8f),Color.black,false);
            for(int x=16;x<=88;x+=8)Beacon(new Vector3(x,3,-196),x%24==0?Alarm:blue,10);
            for(int z=156;z<=188;z+=8)Beacon(new Vector3(16,3,-z),Alarm,9);
            for(int x=24;x<=48;x+=8)Beacon(new Vector3(x,3,-152),blue,9);
            Beacon(new Vector3(48,3,-143),blue,9);Beacon(new Vector3(56,3,-135),Signal,10);
            Equipment("BrokenSlab",new Vector3(73,1.5f,-197.12f),new Vector3(3,3,1.8f));
            Equipment("LabCabinet",new Vector3(57,1.6f,-194.9f),new Vector3(2,3.2f,1.8f));
            Equipment("BrokenSlab",new Vector3(17,1.4f,-173),new Vector3(1.95f,2.8f,3));
            Equipment("LabAnalyzer",new Vector3(32,1.25f,-151),new Vector3(2,2.5f,1.95f));
            Chevron(70,-120,-90,Signal);Chevron(64,-120,180,Signal);
            Chevron(64,-137,180,Signal);Chevron(64,-146,180,Signal);
            Chevron(62.5f,-152,-90,BayPaint);Chevron(65.5f,-152,90,BayPaint);

            Chevron(64,-156,180,Signal);Chevron(64,-168,180,Signal);
            Chevron(64,-176,90,Signal);Chevron(79,-176,90,Signal);
            Chevron(91,-176,90,Signal);Chevron(96,-180,180,Signal);
            Chevron(96,-196,-90,Signal);Chevron(86,-196,-90,Signal);
            Chevron(76,-195,-90,Signal);Chevron(60,-197,-90,Signal);
            Chevron(44,-196,-90,Signal);Chevron(29,-196,-90,Signal);
            Chevron(16,-196,0,Signal);Chevron(16,-185,0,Signal);
            Chevron(15,-175,0,Signal);Chevron(16,-162,0,Signal);
            Chevron(16,-152,90,Signal);Chevron(29,-153,90,Signal);
            Chevron(48,-152,0,Signal);Chevron(48,-136,90,Signal);
            Chevron(56,-136,0,Signal);Chevron(56,-120,-90,Signal);
        }
        bool NearRelay => cooling==CoolingPhase.Quiet &&
            Vector3.Distance(player.viewCamera.transform.position,Origin+RelayPoint)<2.6f;
        void PowerRelay()
        {
            if(!NearRelay)return;
            cooling=CoolingPhase.Alarm;
            relayHandle.transform.localPosition+=Vector3.up*.64f;
            relayHandle.GetComponent<Renderer>().sharedMaterial=Finish(Signal);
            relayLamp.color=Signal;
            Impact(.8f);Say("전원이 들어왔다. 소리를 들었어! 오른쪽 문으로 뛰어!",3);
        }
        // True while the pursuer searches or listens instead of following footprints.
        bool CoolingTick(Vector3 p,float dt)
        {
            if(cooling==CoolingPhase.Approach){
                if(p.z> -132)return false;
                cooling=CoolingPhase.Hide;
                Say("선반 끝에서 좌우로 꺾어 초록색 바닥 안으로!",3);
            }
            var m=monster.position-Origin;
            bool behind=InsideBay(p);
            if(cooling==CoolingPhase.Hide){
                // The outlined bay is authoritative, including its open entrance.
                if(!behind || m.z> -139)return false;
                cooling=CoolingPhase.Search;searchTime=0;
                shelterSide=Mathf.Sign(p.x-64);
                shelfLight.transform.localPosition=new Vector3(64+shelterSide*1.62f,2.25f,-147.8f);
                trail.Clear();Impact(.3f);
            }
            if(cooling==CoolingPhase.Search){
                if(!behind || Mathf.Sign(p.x-64)!=shelterSide){
                    shelfLight.intensity=0;
                    cooling=CoolingPhase.Hide;
                    trail.Enqueue(Origin+new Vector3(64,0,-152));lastTrail=player.transform.position;
                    trail.Enqueue(lastTrail);Say("들켰다! 선반 뒤로 다시 숨어!",2);return false;
                }
                searchTime+=dt;
                InspectShelf(m,dt);
                PursuerDistance=Vector3.Distance(monster.position,player.transform.position);
                storeLamp.intensity=1.25f+.7f*Mathf.Sin(searchTime*4);
                if(searchTime<SweepDuration)return true;
                cooling=CoolingPhase.Quiet;storeLamp.color=Signal;storeLamp.intensity=1.5f;
                trail.Enqueue(Origin+new Vector3(64,0,-152));lastTrail=Origin+new Vector3(64,0,-152);
                Say("놈이 돌아섰다. 녹색 문 너머 차단기를 올려.",3);
            }
            storeOpen=Mathf.Min(1,storeOpen+dt);
            storeDoor.transform.localPosition=new Vector3(64,2.15f+4.4f*storeOpen,-158);
            if(cooling==CoolingPhase.Quiet){
                PursuerDistance=Vector3.Distance(monster.position,player.transform.position);
                if(PursuerDistance<1.05f){Die();return true;}
                if(p.z< -152 && Vector3.Distance(lastTrail,player.transform.position)>.5f){
                    lastTrail=player.transform.position;trail.Enqueue(lastTrail);
                }
                if(!warned && p.x>90){warned=true;Say("정면의 주황색 손잡이! E로 비상문을 열어.",3);}
                return true;
            }
            relayOpen=Mathf.Min(1,relayOpen+dt);
            relayDoor.transform.localPosition=new Vector3(96,2.15f+4.4f*relayOpen,-182);
            if(!ruptured && p.z < -188 && p.x < 61) StartCoroutine(Rupture());
            if(!crossed && p.x<22){crossed=true;Impact(.55f);Say("오른쪽으로 꺾어! 격리문까지 뛰어!",3);}
            return false;
        }

        void BuildPumpWing()
        {
            player.boundary=Mathf.Max(player.boundary,330);
            gateClock=breachClock=slabClock=0;
            gatePassed=gateBroken=bypass=inPumps=finalRun=false;
            gateBars.Clear();
            pumpGate=Equipment("BlastShutter",new Vector3(48,6.45f,-74),new Vector3(4,4.3f,.25f));
            pumpSlab=Equipment("BrokenSlab",new Vector3(66,5.7f,-95.06f),new Vector3(2.4f,3.1f,2));
            Equipment("LabAnalyzer",new Vector3(59,1.2f,-97.1f),new Vector3(2,2.4f,1.6f),90);
            Equipment("BrokenSlab",new Vector3(79,1.42f,-107),new Vector3(2,2.84f,3));
            Equipment("LabCabinet",new Vector3(81.1f,1.58f,-114),new Vector3(1.8f,3.16f,2.2f));
            Equipment("BrokenSlab",new Vector3(47,1.5f,-119),new Vector3(4,3,2));
            for(int i=0;i<6;i++)
                gateBars.Add(Box("Shutter countdown",new Vector3(46.5f+.6f*i,3.58f,-73.7f),new Vector3(.52f,.21f,.09f),Alarm,false));
            Beacon(new Vector3(48,3,-72),Alarm,7);
            gateLamp=practicals[practicals.Count-1];
            var cold=new Color(.45f,.74f,.92f);
            for(int z=44;z<=92;z+=8)Beacon(new Vector3(48,3,-z),cold,9);
            for(int z=68;z<=88;z+=10)Beacon(new Vector3(36,3,-z),Signal,9);
            for(int x=48;x<=80;x+=8) {
                Beacon(new Vector3(x,3,-96),x==64?Alarm:cold,10);
                Beacon(new Vector3(x,3,-120),Alarm,9);
            }
            Beacon(new Vector3(80,3,-108),cold,10);
            Chevron(9,-1.06f,90,Signal);Chevron(14,-1.05f,43,Signal);
            Chevron(17.5f,1.15f,90,Signal);Chevron(20.5f,1.08f,137,Signal);
            Chevron(24,-1.4f,90,Signal);Chevron(27,-1.36f,39,Signal);
            Chevron(30,1.12f,90,Signal);Chevron(47.8f,0,180,Signal);
            Chevron(48,-17,180,Signal);
            Chevron(49.45f,-42,180,Signal);Chevron(49.45f,-49,180,Signal);
            Chevron(48,-55,180,Signal);Chevron(48,-61,180,Signal);
            Chevron(46,-68,-90,Signal);Chevron(40,-68,-90,Signal);
            Chevron(36,-70,180,Signal);Chevron(36,-82,180,Signal);
            Chevron(38,-88,90,Signal);Chevron(45,-88,90,Signal);
            Chevron(48,-90,180,Signal);Chevron(50,-96,90,Signal);
            Chevron(57,-95.1f,90,Signal);Chevron(64,-97,90,Signal);
            Chevron(79.5f,-96,180,Signal);Chevron(81,-104,180,Signal);
            Chevron(79,-112,180,Signal);
            Chevron(80,-119.8f,-90,Signal);Chevron(77,-120,-90,Signal);
            BuildCooling();
            DressStorage();
            BuildStorageDust();
            BuildColdAisle();
            sealTime=0;
            isolation=Equipment("BlastShutter",new Vector3(55,6.2f,-120),new Vector3(.2f,4,4),90);
            Target(new Vector3(53.6f,.85f,-124),Interaction.Vent,"환풍구 진입");
        }

        void PumpTick(Vector3 p,float dt)
        {
            if(gateClock==0)Say("방화 셔터가 닫힌다! 늦으면 오른쪽 정비 통로로!",3);
            float previous=gateClock;
            gateClock+=dt;
            if(p.z<= -75 && p.x>46 && !bypass)gatePassed=true;
            if(!bypass && !gatePassed && p.x<45 && p.z> -90){
                bypass=true;Say("배관을 따라 돌아가! 끝에서 왼쪽!",2);
            }
            const float deadline=3.55f;
            if(!gateBroken){
                int lit=Mathf.CeilToInt(6*Mathf.Clamp01(1-gateClock/deadline));
                for(int i=0;i<gateBars.Count;i++)gateBars[i].SetActive(i<lit);
                gateLamp.intensity=lit>0?1.6f+Mathf.Sin(gateClock*12):.65f;
                // Don't drop the door through either actor.
                var m=monster.position-Origin;
                if(Mathf.Abs(p.z+74)<1 && p.x>46 && gateClock>=deadline && previous<=deadline && !gatePassed)
                    gateClock=deadline;
                float drop=Mathf.Clamp01((gateClock-deadline)/.55f);
                pumpGate.transform.localPosition=new Vector3(48,6.45f-4.3f*drop*drop,-74);
                if(m.x>46 && m.z< -72.7f && m.z> -75 && !bypass){
                    if(breachClock==0)Impact(.6f);
                    breachClock+=dt;
                    if(breachClock>.85f || drop<.5f){
                        gateBroken=true;Impact();pumpGate.SetActive(false);
                        gateLamp.intensity=.25f;
                        foreach(var bar in gateBars)bar.SetActive(false);
                    }
                }
            }
            if(!inPumps && p.z< -93){
                inPumps=true;Impact(.4f);Say("왼쪽 펌프실로! 바닥 화살표를 따라가!",2);
            }
            if(inPumps && p.x>55 && slabClock<1){
                slabClock=Mathf.Min(1,slabClock+dt);
                pumpSlab.transform.localPosition=new Vector3(66,5.7f-4.15f*slabClock*slabClock,-95.06f);
                if(slabClock>=1)Impact(.85f);
            }
            if(!finalRun && p.z< -110){
                finalRun=true;Impact(.5f);Say("끝에서 오른쪽! 보관실에서 놈을 따돌려!",3);
            }
        }


        void PreparePipeLeak()
        {
            leak=new GameObject("Ruptured supply");
            leak.transform.SetParent(escape,false);
            leak.SetActive(false);
            var impact=new Vector3(40,.036f,-.48f);
            var source=new Vector3(40,3.4f,1.65f);
            leak.transform.localPosition=impact;
            var fx=Instantiate(pipeWater,leak.transform,false);
            var waterShader=Resources.Load<Shader>("D9/PipeWater");
            foreach(var ps in fx.GetComponentsInChildren<ParticleSystem>(true))
            {
                var main=ps.main;
                bool jet=ps.name=="beam";
                bool foam=ps.name.StartsWith("splash");
                bool first=ps.name.EndsWith("_start");
                main.loop=!first;
                main.playOnAwake=true;
                main.startDelay=jet?0f:.14f;
                main.scalingMode=ParticleSystemScalingMode.Local;
                main.startColor=new Color(1,1,1,foam?.92f:.98f);
                var fade=ps.colorOverLifetime;
                var gradient=new Gradient();
                gradient.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(new Color(.83f,.81f,.70f),1)},
                    new[]{new GradientAlphaKey(1,0),new GradientAlphaKey(1,.8f),new GradientAlphaKey(.15f,1)});
                fade.enabled=true;fade.color=gradient;
                if(jet){
                    // The authored beam extends seven metres up from its splash point.
                    var span=source-impact;
                    ps.transform.localRotation=Quaternion.FromToRotation(Vector3.up,span);
                    const float width=1.72f;
                    ps.transform.localScale=new Vector3(width,span.magnitude/7f,width);
                    player.SetPressureRoot(leak.transform);
                    player.AddStream(span,Vector3.zero,.75f*width);
                    main.duration=1.55f;
                }else if(ps.gameObject==fx){
                    main.startSizeMultiplier*=.58f;
                }else ps.transform.localScale=Vector3.one*(foam?.61f:.67f);
                var renderer=ps.GetComponent<ParticleSystemRenderer>();
                if(ps.gameObject==fx){
                    renderer.enabled=false;
                    continue;
                }
                if(foam){
                    var sheet=ps.textureSheetAnimation;
                    sheet.enabled=false;
                    renderer.SetActiveVertexStreams(new List<ParticleSystemVertexStream>{
                        ParticleSystemVertexStream.Position,ParticleSystemVertexStream.Normal,
                        ParticleSystemVertexStream.Color,ParticleSystemVertexStream.UV});
                    renderer.renderMode=ParticleSystemRenderMode.Billboard;
                    renderer.alignment=ParticleSystemRenderSpace.Velocity;
                    main.startSize3D=true;
                    main.startSizeX=.16f; main.startSizeY=.29f; main.startSizeZ=.1f;
                    var emission=ps.emission;
                    emission.rateOverTime=285;
                    main.startSpeedMultiplier*=1.35f;
                    main.maxParticles=420;
                }
                var mat=new Material(waterShader);
                mat.SetVector("_Impact",leak.transform.position);
                mat.SetFloat("_Mode",jet?0:foam?1:ps.name.Contains("ring")?3:2);
                renderer.sharedMaterial=mat;
                ps.gameObject.AddComponent<PropMaterialLifetime>().owned=mat;
            }
            BuildCascade(source-impact,waterShader);
        }

        void BuildCascade(Vector3 source,Shader shader)
        {
            var vertices=new List<Vector3>();
            var uv=new List<Vector2>();
            var indices=new List<int>();
            Material Layer(float mode,Vector3 at)
            {
                var mat=new Material(shader);
                mat.SetFloat("_Mode",mode);
                mat.SetVector("_Impact",leak.transform.position+at);
                leak.AddComponent<PropMaterialLifetime>().owned=mat;
                return mat;
            }
            var droplets=Layer(1,Vector3.zero); droplets.renderQueue=3002;
            var mist=Layer(5,Vector3.zero); mist.renderQueue=3001;
            void Splash(Vector3 end,bool burst)
            {
                var obj=Instantiate(burst?pipeBurst:pipeSplash,leak.transform,false);
                obj.transform.localPosition=end;
                var ring=Layer(3,end);
                foreach(var ps in obj.GetComponentsInChildren<ParticleSystem>(true)){
                    var r=ps.GetComponent<ParticleSystemRenderer>();
                    // The one-shot prefab owns these as sub-emitters. Release them before
                    // activation so the impact can run continuously after the burst ends.
                    if(!burst){
                        var subs=ps.subEmitters;
                        for(int i=subs.subEmittersCount-1;i>=0;i--)subs.RemoveSubEmitter(i);
                        subs.enabled=false;
                    }
                    bool spray=ps.name is "particles" or "splash_long" or "splash_particles";
                    bool haze=ps.name is "splash_ground" or "splash_view";
                    if(!spray&&!haze&&ps.name!="water_ring"){
                        r.enabled=false;
                        var unused=ps.emission;unused.enabled=false;
                        continue;
                    }
                    var m=ps.main;
                    m.loop=!burst;m.playOnAwake=true;m.cullingMode=ParticleSystemCullingMode.AlwaysSimulate;m.startDelay=burst?0:.18f;
                    m.startColor=Color.white;m.scalingMode=ParticleSystemScalingMode.Local;
                    var tint=ps.colorOverLifetime;tint.enabled=false;
                    if(ps.name=="water_ring"){
                        ps.transform.localScale=Vector3.one*.46f;
                        r.sharedMaterial=ring;
                        continue;
                    }
                    r.sharedMaterial=haze?mist:droplets;
                    var sheet=ps.textureSheetAnimation;sheet.enabled=false;
                    r.SetActiveVertexStreams(new List<ParticleSystemVertexStream>{ParticleSystemVertexStream.Position,
                        ParticleSystemVertexStream.Normal,ParticleSystemVertexStream.Color,ParticleSystemVertexStream.UV});
                    r.renderMode=ParticleSystemRenderMode.Billboard;
                    r.alignment=haze?ParticleSystemRenderSpace.View:ParticleSystemRenderSpace.Velocity;
                    var shape=ps.shape;shape.enabled=true;shape.shapeType=ParticleSystemShapeType.Cone;
                    shape.rotation=new Vector3(-90,0,0);shape.angle=burst?70:haze?60:46;shape.radius=burst?.76f:.42f;
                    ps.transform.localRotation=Quaternion.identity;
                    ps.transform.localScale=Vector3.one;
                    var velocity=ps.velocityOverLifetime;velocity.enabled=false;
                    var limit=ps.limitVelocityOverLifetime;limit.enabled=false;
                    var force=ps.forceOverLifetime;force.enabled=false;
                    var size=ps.sizeOverLifetime;size.enabled=true;size.separateAxes=false;
                    size.size=new ParticleSystem.MinMaxCurve(1f,new AnimationCurve(
                        new Keyframe(0,haze?.32f:1f),new Keyframe(.38f,1f),new Keyframe(1,0)));
                    m.startLifetime=new ParticleSystem.MinMaxCurve(.46f,haze?.74f:1.02f);
                    m.startSpeed=new ParticleSystem.MinMaxCurve(haze?.65f:2.6f,haze?1.55f:burst?7:6.2f);
                    m.gravityModifier=haze?0:1.15f;
                    m.startSize3D=true;m.startSizeX=haze?1.65f:.084f;m.startSizeY=haze?1.38f:.19f;
                    if(!burst && ps.name=="particles"){
                        // A steep inner plume rises about a metre; the outer spray stays wide.
                        shape.angle=29f;
                        shape.randomDirectionAmount=0;
                        shape.sphericalDirectionAmount=0;
                        shape.radius=.33f;
                        m.startSpeed=new ParticleSystem.MinMaxCurve(4.65f,5.25f);
                        m.startLifetime=new ParticleSystem.MinMaxCurve(.83f,1.04f);
                        m.startSizeX=.092f;
                        m.startSizeY=.22f;
                    }
                    m.maxParticles=burst?180:210;
                    var emission=ps.emission;emission.enabled=true;emission.rateOverTime=burst?0:haze?18:180;
                    emission.SetBursts(new[]{new ParticleSystem.Burst(0,(short)(burst?125:15))});
                }
            }
            Splash(Vector3.zero,true);
            foreach(int side in new[]{-1,1})
            for(int layer=0;layer<3;layer++){
                var start=source+new Vector3(side*(.32f+.48f*layer),-.13f*layer,0);
                var end=new Vector3(side*(1.65f+.47f*layer),-.032f,layer==0?-.66f:layer==1?.26f:1.38f);
                float radius=.44f-layer*.068f;
                Vector3 Point(float t)=>Vector3.Lerp(start,end,t)+Vector3.up*(2.55f*t*(1-t));
                for(int j=0;j<4;j++)player.AddStream(Point(j*.25f),Point((j+1)*.25f),radius);
                Splash(end,false);
                const int rings=72, sides=36;
                for(int j=0;j<=rings;j++){
                    float t=(float)j/rings;
                    var tangent=(Point(t+.01f)-Point(t-.01f)).normalized;
                    var across=Vector3.Cross(tangent,Vector3.forward).normalized;
                    var depth=Vector3.Cross(tangent,across);
                    for(int k=0;k<=sides;k++){
                        float a=k*2*Mathf.PI/sides;
                        int v=vertices.Count;
                        vertices.Add(Point(t)+radius*((1+1.1f*t)*Mathf.Cos(a)*across+.63f*Mathf.Sin(a)*depth));
                        uv.Add(new Vector2((float)k/sides,t));
                        if(j>0&&k>0)indices.AddRange(new[]{v-sides-2,v-1,v,v-sides-2,v,v-sides-1});
                    }
                }
            }
            var mesh=new Mesh{name="Ruptured main / spray fan"};
            mesh.SetVertices(vertices);mesh.SetUVs(0,uv);mesh.SetTriangles(indices,0);mesh.RecalculateNormals();
            leak.AddComponent<MeshFilter>().sharedMesh=mesh;
            leak.AddComponent<MeshRenderer>().sharedMaterial=Layer(4,Vector3.zero);
            leak.AddComponent<PropMaterialLifetime>().ownedMesh=mesh;
        }

        Vector3 lastDeckPosition;

        // Query only this chase map. Other scene floors can overlap it in world space.
        static Vector3 EscapeEntry(Transform map, bool vent)
        {
            Physics.SyncTransforms();
            var expected=map.position+Vector3.up*(vent?0f:-2f);
            var ray=new Ray(expected+Vector3.up*1.4f,Vector3.down);
            foreach(var floor in map.GetComponentsInChildren<MeshCollider>()){
                if(!floor.name.StartsWith("Deck"))continue;
                if(floor.Raycast(ray,out var hit,2f) && hit.normal.y>.7f)
                    return hit.point+Vector3.up*.07f;
            }
            // Keep the entry supported even if a platform fails to cook the deck.
            var pad=new GameObject("Entry support").AddComponent<BoxCollider>();
            pad.transform.SetParent(map,false);
            pad.transform.position=expected-Vector3.up*.1f;
            pad.size=new Vector3(3,.2f,3);
            Physics.SyncTransforms();
            return expected+Vector3.up*.07f;
        }

        void StartEscape(bool vent)
        {
            if(!escape)BuildEscape(vent);
            slideUntil=0;
            if(vent){
                ambushMask=0;shutterTime=secondTime=0;
                exitTrip.elapsed=0;
                exitTrip.pivot.localRotation=Quaternion.Euler(-57,0,0);
                sprinting=false;
                score.volume=surge.volume=0;
                surge.Stop();
                score.Play();
                doorA.transform.localPosition=new Vector3(27.34f,2.5f,0);
                doorB.transform.localPosition=new Vector3(55.34f,-1.5f,-36);
                RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;
                RenderSettings.ambientLight=new Color(.203f,.21f,.225f);
                RenderSettings.reflectionIntensity=.12f;
                RenderSettings.fogColor=new Color(.012f,.009f,.011f);
            }
            Rules.stage=vent?Stage.Vent:Stage.Chase;
            player.SetThirdPerson(false);
            player.SetCrawling(vent);
            player.GetComponent<CharacterController>().stepOffset=.27f;
            player.GetComponent<CharacterController>().slopeLimit=42;
            lastDeckPosition=EscapeEntry(escape,vent);
            player.Teleport(lastDeckPosition,Quaternion.Euler(0,90,0));
            Physics.SyncTransforms();
            lastTrail=player.transform.position;trail.Clear();trail.Enqueue(lastTrail);
            monster.localScale=monsterRestScale*(vent?.69f:1);
            monster.position=lastTrail+Vector3.left*9;monster.gameObject.SetActive(true);
            FaceTravel(Vector3.right);
            var driver=monster.GetComponentInChildren<ProjectNullAnimationDriver>();
            if(driver)driver.SetPursuit(this);
            var visual=monster.GetComponentInChildren<MarrowVisual>();
            if(visual)visual.pursuit=this;
            Busy=false;player.InputBlocked=false;hud.Capture(true);
            Say(vent?"셔터가 닫히면 옆길로! 끝에서 철창 레버를 당기세요.":"달리세요! 무너진 통로 앞에서 Ctrl 또는 C로 슬라이딩",4);
        }
        sealed class TripSwitch
        {
            public Transform pivot;
            public float elapsed;
            public Vector3 point;
        }
        TripSwitch exitTrip;
        float sealTime;
        GameObject isolation;
        TripSwitch BuildTrip(Vector3 point,float yaw)
        {
            var rot=Quaternion.Euler(0,yaw,0);
            var root=new GameObject("Emergency grille lever").transform;
            root.SetParent(escape,false);root.localPosition=point;root.localRotation=rot;
            var iron=new Color(.19f,.17f,.14f);
            Transform Part(Transform parent,string name,Vector3 pos,Vector3 size,Color finish){
                var t=Box(name,pos,size,finish,false).transform;
                t.SetParent(parent,false);return t;
            }
            var localLamp=new GameObject("Lever task light").AddComponent<Light>();
            localLamp.transform.SetParent(root,false);
            localLamp.transform.localPosition=new Vector3(.24f,.31f,.67f);
            localLamp.range=1.55f;localLamp.intensity=.68f;
            localLamp.color=new Color(1,.72f,.45f);
            practicals.Add(localLamp);
            var shell=Resources.Load<GameObject>("D9/DuctLeverBase");
            if(shell){
                var baseModel=Instantiate(shell,root,false);
                var paint=Resources.Load<Texture2D>("D9/DuctLeverPaint");
                var mat=new Material(Finish(iron)){mainTexture=paint,color=paint?Color.white:new Color(.77f,.44f,.08f)};
                baseModel.AddComponent<PropMaterialLifetime>().owned=mat;
                foreach(var r in baseModel.GetComponentsInChildren<Renderer>())r.sharedMaterial=mat;
            }else Part(root,"Safety housing",Vector3.zero,new Vector3(.39f,.63f,.14f),new Color(.79f,.46f,.05f));
            Part(root,"Recess",Vector3.forward*.075f,new Vector3(.13f,.49f,.025f),iron);
            var hinge=new GameObject("Pivot").transform;hinge.SetParent(root,false);hinge.localPosition=Vector3.forward*.095f;
            Part(hinge,"Steel shaft",Vector3.forward*.137f,new Vector3(.044f,.05f,.274f),Color.gray);
            Part(hinge,"Pull grip",Vector3.forward*.27f,new Vector3(.32f,.079f,.083f),Alarm);
            for(int i=-1;i<=1;i+=2)
                Part(hinge,"Grip stop",new Vector3(.16f*i,0,.27f),new Vector3(.035f,.096f,.096f),iron);
            hinge.localRotation=Quaternion.Euler(-57,0,0);
            return new TripSwitch{pivot=hinge,point=point};
        }
        TripSwitch NearbyTrip(){
            if(!duct || Rules.stage!=Stage.Vent || exitTrip==null || exitTrip.elapsed>0)return null;
            return Vector3.Distance(player.viewCamera.transform.position,Origin+exitTrip.point)<2.24f?exitTrip:null;
        }
        void PullTrip(TripSwitch trip){
            if(trip==null || trip!=NearbyTrip() || !Rules.Escape())return;
            trip.elapsed=.001f;
            Impact(.28f);
            StartCoroutine(Ending());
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
            Impact(.7f);
            Say(bit==4?"오른쪽에서 온다! 왼쪽으로!":bit==2?"오른쪽이다! 왼쪽으로 꺾어!":"앞이 막혔다! 오른쪽 경사로로!",1.4f);
        }
        void EscapeTick()
        {
            var feet=player.transform.position;
            if(feet.y<Origin.y+(duct?-4.6f:-2.6f)){
                player.Teleport(lastDeckPosition,player.transform.rotation);
                return;
            }
            if(player.GetComponent<CharacterController>().isGrounded &&
               Physics.Raycast(feet+Vector3.up*.25f,Vector3.down,out var ground,.5f,
                   Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) &&
               ground.transform.IsChildOf(escape) && ground.collider.name.StartsWith("Deck") &&
               ground.normal.y>.7f)
                lastDeckPosition=ground.point+Vector3.up*.07f;
            var p=player.transform.position-Origin;
            float dt=Time.deltaTime;
            if(duct){
                if((ambushMask&8)==0 && p.x>21 && Mathf.Abs(p.z)<1){
                    Surprise(8,true,new Vector3(31.6f,0,0));
                    FaceTravel(Vector3.left);
                    Say("정면이다! 오른쪽으로 꺾어!",2);
                }
                Shutter(doorA,ref shutterTime,p.x>24.45f && Mathf.Abs(p.z)<1,0);
                Shutter(doorB,ref secondTime,p.x>51.85f && Mathf.Abs(p.z+36)<1,-4);
                Surprise(1,p.x>34&&Mathf.Abs(p.z+20)<1.2f,new Vector3(46,0,-20));
                Surprise(2,p.x<15&&Mathf.Abs(p.z+12)<1.2f,new Vector3(10,-4,-8));
                Surprise(4,p.x<16&&Mathf.Abs(p.z+36)<1.2f,new Vector3(6,-4,-36));
            }else{
                if(p.x>18&&!falling){falling=true;Impact();StartCoroutine(Collapse());}
                if(p.x>35&&!burst){
                    burst=true;Impact();
                    StartCoroutine(FlashPipe());
                }
                if(p.x>42&&!sealedRoom){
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
                if(p.z< -60 || gateClock>0)PumpTick(p,dt);
                if(finalRun && CoolingTick(p,dt))return;
                if((crossed && p.x<53.6f && Mathf.Abs(p.z+120)<2.1f) || sealTime>0){
                    sealTime+=dt;
                    float drop=Mathf.Clamp01(sealTime/.48f);
                    isolation.transform.localPosition=new Vector3(55,6.2f-4.2f*drop*drop,-120);
                }
                if(sealTime>=.48f){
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

                    Say("정전이다. 환풍구를 찾아라!",3);return;
                }
            }
            var foot=player.transform.position;
            if(Vector3.Distance(lastTrail,foot)>.45f){lastTrail=foot;trail.Enqueue(foot);}
            // Carry unused movement across trail points instead of losing it every frame.
            float speed=duct?3.48f:3.45f;
            if(!duct && (gateClock>0 || (sealedRoom && p.z< -6))){
                speed=Mathf.Lerp(3.6f,finalRun?6.3f:5.7f,Mathf.InverseLerp(9,34,trail.Count));
                if(cooling==CoolingPhase.Hide && monster.position.z-Origin.z< -136)speed=2.55f;
                if(cooling==CoolingPhase.Alarm && trail.Count>38)speed=8.25f;
                if(breachClock>0 && !gateBroken)speed=0;
            }
            // Close the gap along the actual route, including the final two corners.
            if(duct && p.y < -2 && p.x>25 && p.z<=-34){
                float lead=Vector3.Distance(foot,monster.position);
                speed=Mathf.Clamp(4.65f+(lead-2.25f)*1.25f,3.35f,8.2f);
                // Pause once on the second shutter impact before checking for a sprint.
                if(secondTime>0 && secondTime<.7f) speed=0;
                if(!sprinting && speed>5.1f){
                    sprinting=true;
                    surge.Play();
                }
            }
            if(duct && (ambushMask&8)!=0 && (ambushMask&19)==0 && monster.position.x>Origin.x+26){
                trail.Clear();lastTrail=foot;trail.Enqueue(foot);
                // Leave room for the forward reach of the skull and wrists at the grille.
                bool shielded=shutterTime>0;
                float stop=shielded?29.12f:27.98f;
                var before=monster.position;
                monster.position=Vector3.MoveTowards(before,Origin+new Vector3(stop,0,0),dt*2.48f);
                FaceTravel(Vector3.left);
                PursuerDistance=Vector3.Distance(monster.position,foot);
                if(!shielded && monster.position.x<=Origin.x+28 && p.z>-.96f && p.x>23)Die();
                if(!shielded && p.z<=-.96f)ambushMask|=16;
                return;
            }
            var previousHunter=monster.position;
            float budget=speed*dt;
            while(trail.Count>0 && budget>0){
                float distance=Vector3.Distance(monster.position,trail.Peek());
                if(distance>budget)break;
                monster.position=trail.Dequeue();
                budget-=distance;
            }
            var goal=trail.Count>0?trail.Peek():foot;


            monster.position=Vector3.MoveTowards(monster.position,goal,budget);
            FaceTravel(monster.position-previousHunter);
            PursuerDistance=Vector3.Distance(monster.position,foot);
            if(PursuerDistance<(duct?1.53f:1.05f))Die();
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
            if(player)player.SetPressureRoot(null);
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
            var sparks=new GameObject("Pipe sparks");
            sparks.transform.SetParent(escape,false);
            sparks.transform.localPosition=new Vector3(40,3.4f,1.65f);
            sparks.transform.localRotation=Quaternion.Euler(122,0,0);
            var ps=sparks.AddComponent<ParticleSystem>();
            ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var renderer=ps.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode=ParticleSystemRenderMode.Mesh;
            renderer.mesh=Resources.GetBuiltinResource<Mesh>("Sphere.fbx");
            var main=ps.main;main.loop=false;main.startSize=.046f;main.startSpeed=11;main.startLifetime=.55f;
            var emission=ps.emission;emission.enabled=false;
            var shape=ps.shape;shape.angle=68;
            ps.GetComponent<Renderer>().sharedMaterial=Finish(new Color(1,.38f,.06f));
            ps.Emit(240);Destroy(sparks,1);
            for(float t=0;t<1.1f;t+=Time.deltaTime){
                l.intensity=1.35f+54*Mathf.Exp(-t*18);
                if(t>.37f && !leak.activeSelf){
                    leak.SetActive(true);
                    foreach(var layer in leak.GetComponentsInChildren<ParticleSystem>())
                        layer.Play(false);
                }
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
