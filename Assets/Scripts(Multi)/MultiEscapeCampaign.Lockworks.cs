using UnityEngine;
using System.IO;
using System.Collections.Generic;

namespace FacilityEscape
{
    public sealed partial class MultiEscapeCampaign
    {
        // Lockworks.blend export: named triangle lists in metres, with a palette index per face.
        readonly Dictionary<string,Mesh> kit = new Dictionary<string,Mesh>();
        readonly Dictionary<string,Material[]> finishes = new Dictionary<string,Material[]>();
        readonly Transform[] plungers = new Transform[17];
        Material readyLamp, activeLamp;

        void LoadKit()
        {
            Material Finish(Color tint, float metal)
            {
                var m = new Material(Shader.Find("Standard")) { color = tint };
                m.SetFloat("_Metallic",metal);
                m.SetFloat("_Glossiness",.36f);
                owned.Add(m);
                return m;
            }
            unlitSegment=Finish(new Color(.06f,.09f,.09f),.1f);
            readyLamp = Glow(new Color(.09f,.84f,.77f));
            activeLamp = Glow(new Color(.45f,1,.22f));
            var glass=Finish(new Color(.31f,.55f,.59f,.14f),.1f);
            glass.SetOverrideTag("RenderType","Transparent");
            glass.SetFloat("_Mode",2);glass.SetInt("_SrcBlend",5);glass.SetInt("_DstBlend",10);
            glass.SetInt("_ZWrite",0);glass.EnableKeyword("_ALPHABLEND_ON");glass.renderQueue=3000;
            var palette = new[] {
                Finish(new Color(.105f,.14f,.16f),.46f), Finish(new Color(.34f,.415f,.43f),.54f),
                Finish(new Color(.65f,.68f,.64f),.67f), Finish(new Color(.77f,.16f,.08f),.19f),
                readyLamp, Finish(new Color(.22f,.31f,.37f),0),Finish(new Color(.88f,.51f,.12f),.25f),glass
            };
            ReadParts("Lockworks",palette);
            ReadParts("EvidenceHardware",palette);

        }
        void ReadParts(string file,Material[] palette)
        {
            using var stream = new MemoryStream(Resources.Load<TextAsset>("Foundry/"+file).bytes);
            using var reader = new BinaryReader(stream);
            while(stream.Position < stream.Length)
            {
                string id = reader.ReadString();
                int count = reader.ReadInt32();
                var vertices = new Vector3[count*3];
                var indices = new SortedDictionary<byte,List<int>>();
                for(int i=0;i<count;i++)
                {
                    byte slot=reader.ReadByte();
                    if(!indices.TryGetValue(slot,out var list)) indices[slot]=list=new List<int>();
                    for(int j=0;j<3;j++)
                    {
                        int n=i*3+j;
                        vertices[n]=new Vector3(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());
                        list.Add(n);
                    }
                }
                var mesh=new Mesh { name=id, vertices=vertices, subMeshCount=indices.Count };
                var materials=new List<Material>();
                foreach(var item in indices)
                {
                    mesh.SetTriangles(item.Value,materials.Count);
                    materials.Add(palette[item.Key]);
                }
                mesh.RecalculateNormals();
                owned.Add(mesh);
                kit[id]=mesh;
                finishes[id]=materials.ToArray();
            }
        }

        internal Transform Part(string id,Transform parent)
        {
            var go=new GameObject(id,typeof(MeshFilter),typeof(MeshRenderer));
            go.layer=parent.gameObject.layer;
            go.transform.SetParent(parent,false);
            go.GetComponent<MeshFilter>().sharedMesh=kit[id];
            go.GetComponent<MeshRenderer>().sharedMaterials=finishes[id];
            return go.transform;
        }

        // Segment order: top, upper right, lower right, bottom, lower left, upper left, middle.
        static readonly int[] Numerals={63,6,91,79,102,109,125,7,127,111};
        readonly Transform[] counters=new Transform[6];
        readonly Transform[] scanKeys=new Transform[3];
        readonly Renderer[,] segments=new Renderer[6,7];
        readonly int[] lastValue={-1,-1,-1,-1,-1,-1};
        readonly float[] contactAt=new float[6];
        readonly string[] stamps={"PulseStamp","IrisStamp","PalmStamp"};
        Material unlitSegment;

        void InstallCounter(int id, Transform parent, Vector3 center, float scale)
        {
            var frame=counters[id]=Part("CounterBezel",parent);
            frame.localPosition=center;
            frame.localScale=Vector3.one*scale;
            Vector2[] pos={new(0,.044f),new(.025f,.022f),new(.025f,-.022f),
                new(0,-.044f),new(-.025f,-.022f),new(-.025f,.022f),Vector2.zero};
            for(int n=0;n<7;n++){
                var fil=Part("Filament",frame);
                fil.localPosition=new Vector3(pos[n].x,pos[n].y,-.003f);
                if(n!=0 && n!=3 && n!=6)fil.localRotation=Quaternion.Euler(0,0,90);
                segments[id,n]=fil.GetComponent<Renderer>();
            }
        }

        void TickCounters()
        {
            for(int id=0;id<6;id++){
                int value=id<3 ? State.code[id] : State.entry[id-3];
                if(value!=lastValue[id]){
                    for(int n=0;n<7;n++)
                        segments[id,n].sharedMaterial=(Numerals[value]&(1<<n))!=0?readyLamp:unlitSegment;
                    if(lastValue[id]>=0 && id>=3)contactAt[id]=Time.unscaledTime+.32f;
                    lastValue[id]=value;
                }
                if(id<3){
                    bool logged=(State.evidence&(1<<id))!=0;
                    var key=scanKeys[id];
                    if(pressed[id]!=logged){
                        pressed[id]=logged;
                        var r=key.GetComponent<Renderer>();
                        var mats=r.sharedMaterials;
                        mats[1]=logged?activeLamp:readyLamp;
                        r.sharedMaterials=mats;
                        contactAt[id]=Time.unscaledTime+.32f;
                    }
                }
                float time=contactAt[id]-Time.unscaledTime;
                float down=Mathf.SmoothStep(0,1,Mathf.Min((.22f-time)/.07f,time/.12f));
                var cap=id<3?scanKeys[id]:counters[id];
                var pos=cap.localPosition;
                pos.z=id<3?-.074f+.012f*down:-.172f+.017f*down;
                cap.localPosition=pos;
            }
        }

        // Meshy props are centred in their prefabs. Fit uniformly to the free floor
        // area and use their rendered footprint for movement and interaction rays.
        void InstallRouteProps(Transform course)
        {
            void Prop(string id,float x,float z,float yaw,float height,float floor=0)
            {
                var source=Resources.Load<GameObject>("Foundry/RouteProps/"+id);
                var go=Instantiate(source,course,false);
                var tr=go.transform;
                var mesh=go.GetComponentInChildren<MeshRenderer>();
                tr.localScale*=height/mesh.bounds.size.y;
                tr.rotation=Quaternion.Euler(0,yaw,0);
                tr.position=new Vector3(x,floor+height*.5f,z);
                if(id=="oxygen_manifold")
                {
                    var plate=Part("RegulatorMount",course);
                    plate.rotation=tr.rotation*Quaternion.Euler(0,180,0);
                    plate.position=tr.position-tr.forward*.286f;
                }
                var b=mesh.bounds;
                var col=go.AddComponent<BoxCollider>();
                col.size=tr.InverseTransformVector(b.size);
                col.size=new Vector3(Mathf.Abs(col.size.x),Mathf.Abs(col.size.y),Mathf.Abs(col.size.z));
                col.center=tr.InverseTransformPoint(b.center);
            }
            void Accent(Vector3 at,Color color,float intensity)
            {
                var light=new GameObject("Service bay light").AddComponent<Light>();
                light.transform.SetParent(course,false);
                light.transform.position=at;
                light.range=4.8f;light.color=color;light.intensity=intensity;
                light.renderMode=LightRenderMode.ForceVertex;
            }
            // Keep the inside of each turn clear for the pursuit path.
            Prop("oxygen_manifold",1.52f,28.45f,-90,.99f,1.12f);
            Prop("medical_cart",1.47f,36.4f,-90,1.19f);
            Prop("emergency_shower",.82f,39.46f,180,2.39f);
            Accent(new Vector3(.5f,2.7f,37.6f),new Color(.36f,.69f,1),1.65f);
            Prop("biohazard_bin",-4.25f,39.39f,180,.97f);
            Prop("decon_sprayer",-12.99f,31.4f,90,.95f);
            Accent(new Vector3(-12.16f,2.23f,31.6f),new Color(1,.51f,.17f),1.84f);
            Prop("oxygen_manifold",-27.5f,27.1f,90,1.02f,1.18f);
            Prop("emergency_shower",-27.41f,23.58f,90,2.26f);
            Accent(new Vector3(-26.1f,2.47f,25.1f),new Color(.3f,.97f,.83f),1.45f);
            Prop("biohazard_bin",-27.35f,39.34f,180,.94f);
            Prop("broken_server_rack",-38.1f,36.98f,0,1.67f);
            Accent(new Vector3(-38.8f,2.35f,38.14f),new Color(.92f,.33f,.19f),1.68f);
            Prop("medical_cart",-44.8f,47.15f,90,1.25f);
            Prop("broken_server_rack",-45.65f,49.3f,90,1.81f);
            Prop("decon_sprayer",-38.38f,57.4f,-90,1.06f);
            Accent(new Vector3(-44.25f,2.42f,48),new Color(.46f,.71f,.95f),1.5f);
        }

        void FitHardware()
        {
            LoadKit();
            var evidence=transform.Find("02_EvidenceRoom");
            foreach(var label in evidence.GetComponentsInChildren<TextMesh>())
                if(label.name=="EvidenceCaption" || label.name=="Submit" || label.name=="ChapterTitle" || label.name=="DoorOrder" || label.name=="Warning")
                    label.GetComponent<Renderer>().enabled=false;
            for(int i=0;i<3;i++)
            {
                var anchor=targets[i].transform;
                anchor.Find("Interact_"+i).GetComponent<Renderer>().enabled=false;
                var stand=Part("SpecimenCase",anchor);
                stand.localPosition=new Vector3(0,-.54f,.31f);
                var face=stand.gameObject.AddComponent<BoxCollider>();
                face.center=new Vector3(0,.45f,-.329f);
                face.size=new Vector3(.81f,.9f,.063f);
                targets[i].display.GetComponent<Renderer>().enabled=false;
                Part("SpecimenMount",stand).localPosition=Vector3.up*.284f;
                Part(stamps[i],stand).localPosition=new Vector3(-.096f,.114f,-.367f);
                InstallCounter(i,stand,new Vector3(.112f,.114f,-.367f),1.12f);
                var socket=Part("ScanSocket",stand);
                socket.localPosition=new Vector3(.351f,.548f,-.325f);
                scanKeys[i]=Part("ScanKey",socket);
                scanKeys[i].localPosition=Vector3.back*.074f;
                var keyBox=socket.gameObject.AddComponent<BoxCollider>();
                keyBox.size=new Vector3(.135f,.174f,.125f);
                keyBox.center=Vector3.back*.025f;
            }
            var confirm=targets[6].transform.Find("Interact_6").GetComponent<BoxCollider>();
            confirm.center+=confirm.transform.InverseTransformVector(Vector3.back*.072f);
            confirm.size+=Vector3.forward*(.144f/confirm.transform.lossyScale.z);
            Part("CipherFrame",targets[4].transform);
            for(int i=3;i<=5;i++){
                targets[i].display.GetComponent<Renderer>().enabled=false;
                InstallCounter(i,targets[i].transform,Vector3.back*.172f,3.35f);
                var stamp=Part(stamps[i-3],targets[i].transform);
                stamp.localPosition=new Vector3(0,-.26f,-.121f);
                stamp.localScale=Vector3.one*.78f;
            }
            var course=transform.Find("03_Pursuit");
            InstallRouteProps(course);
            var loads=new[]{"CrossBrace","ToolLocker","CagedLoad","ToolLocker","CrossBrace"};
            foreach(var r in course.GetComponentsInChildren<MeshRenderer>()){
                if(!r.name.StartsWith("Section") || !int.TryParse(r.name.Substring(7),out var n) ||
                    n<363 || n>387 || (n-363)%6!=0)continue;
                var cover=Part(loads[(n-363)/6],course);
                var b=r.bounds;
                bool across=b.size.z>b.size.x;
                cover.position=b.center;
                cover.rotation=Quaternion.Euler(0,across?90:0,0);
                cover.localScale=across?new Vector3(b.size.z,b.size.y,b.size.x):b.size;
            }
            for(int j=0;j<4;j++){
                var marker=Part("DuctMarker",course);
                marker.position=new Vector3(-14.8f-j*2.8f,1.14f,24);
                var lamp=marker.gameObject.AddComponent<Light>();
                lamp.color=new Color(.4f,.82f,.9f);
                lamp.range=2.75f;lamp.intensity=.78f;lamp.renderMode=LightRenderMode.ForceVertex;
            }
            foreach(var label in course.GetComponentsInChildren<TextMesh>(true))
                if(label.name!="Role") label.GetComponent<Renderer>().enabled=false;
            foreach(var r in course.GetComponentsInChildren<MeshRenderer>())
            {
                var mat=r.sharedMaterial;
                if(r.transform.parent.name=="GateStripes" || (mat && mat.name.StartsWith("WornSafetyPaint") && !r.name.StartsWith("Lip")))
                    r.enabled=false;
            }
            for(int i=6;i<=16;i++)
            {
                var anchor=targets[i].transform;
                var station=anchor.Find("Station/Housing/Plunger");
                // The foot switch cap sits above the original pedestal collider.
                if (i == 9)
                {
                    var surface = anchor.Find("Station/Housing/Plunger");
                    if (!surface) surface = anchor.Find("Hoist/Plunger");
                    if (surface && !surface.GetComponent<Collider>())
                    {
                        var pad = surface.gameObject.AddComponent<BoxCollider>();
                        pad.size = new Vector3(.29f,.29f,.1f);
                    }
                }
                if(station)
                {
                    plungers[i]=station;
                    continue;
                }
                foreach(var r in anchor.GetComponentsInChildren<MeshRenderer>(true)) r.enabled=false;
                string type=i<=8?"Interlock":i<=11?"Hoist":i==12?"Release":i<=14?"Relay":"Beacon";
                var body=Part(type,anchor);
                float depth=anchor.GetComponentInChildren<BoxCollider>().transform.localScale.z*.5f;
                body.localPosition=Vector3.back*Mathf.Max(0,depth-.08f);
                if(i==6) body.localScale=new Vector3(1.2f,.56f,.8f);
                if(i==11) {body.localRotation=Quaternion.Euler(0,180,0);body.localPosition=Vector3.forward*.04f;}
                if(i==9) {body.localRotation=Quaternion.Euler(90,0,0);body.localPosition=Vector3.up*.27f;}
                if(i==12)
                {
                    var frame=Part("Grille",anchor);
                    frame.localScale=new Vector3(1.07f,.96f,1);
                    body.localPosition=Vector3.back*.15f;
                }
                plungers[i]=Part("Plunger",body);
                plungers[i].localPosition=new Vector3(0,-.025f,-.207f);
            }
        }

        readonly bool[] pressed=new bool[17];
        void TickButtons()
        {
            for(int i=6;i<=16;i++)
            {
                bool on=i switch {
                    6=>State.chapter==EscapeChapter.Chase,
                    7=>State.gateOpen || State.holdAUntil>State.chaseElapsed,
                    8=>State.gateOpen || State.holdBUntil>State.chaseElapsed,
                    9=>State.braceUntil>State.chaseElapsed,
                    10=>State.lifted!=0,11=>State.ropeDown,12=>State.exited!=0,
                    13 or 14=>(State.powerRelays & (1<<(i-13)))!=0,
                    _=>(State.distractions & (1<<(i-15)))!=0
                };
                var cap=plungers[i];
                cap.localPosition=Vector3.MoveTowards(cap.localPosition,new Vector3(0,-.025f,on?-.17f:-.207f),Time.unscaledDeltaTime*.4f);
                if(pressed[i]==on) continue;
                pressed[i]=on;
                var r=cap.GetComponent<MeshRenderer>();
                var mats=r.sharedMaterials;
                mats[1]=on?activeLamp:readyLamp;
                r.sharedMaterials=mats;
            }
        }
    }
}
