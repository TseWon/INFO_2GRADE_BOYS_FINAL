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
            readyLamp = Glow(new Color(.09f,.84f,.77f));
            activeLamp = Glow(new Color(.45f,1,.22f));
            var palette = new[] {
                Finish(new Color(.105f,.14f,.16f),.46f), Finish(new Color(.34f,.415f,.43f),.54f),
                Finish(new Color(.65f,.68f,.64f),.67f), Finish(new Color(.77f,.16f,.08f),.19f),
                readyLamp, Finish(new Color(.22f,.31f,.37f),0)
            };
            using var stream = new MemoryStream(Resources.Load<TextAsset>("Foundry/Lockworks").bytes);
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

        void FitHardware()
        {
            LoadKit();
            var root=transform.root;
            var board=root.Find("05_ObserverWall");
            if(board)
            {
                board.gameObject.SetActive(false);
                Destroy(board.gameObject);
            }
            var door=root.Find("06_Exit/ExitDoor_ReplaceVisual");
            if(door)
            {
                door.GetComponent<Renderer>().enabled=false;
                Part("Grille",door).localScale=new Vector3(1/2.4f,1/3.1f,4);
            }
            var evidence=transform.Find("02_EvidenceRoom");
            foreach(var label in evidence.GetComponentsInChildren<TextMesh>())
                if(label.name=="EvidenceCaption" || label.name=="Submit" || label.name=="ChapterTitle")
                    label.GetComponent<Renderer>().enabled=false;
            for(int i=0;i<3;i++)
            {
                var anchor=targets[i].transform;
                anchor.Find("Interact_"+i).GetComponent<Renderer>().enabled=false;
                var panel=Part("Bulkhead",anchor);
                panel.localScale=new Vector3(.36f,.21f,.64f);
            }
            var course=transform.Find("03_Pursuit");
            foreach(var label in course.GetComponentsInChildren<TextMesh>(true))
                label.GetComponent<Renderer>().enabled=false;
            foreach(var r in course.GetComponentsInChildren<MeshRenderer>())
            {
                var mat=r.sharedMaterial;
                if(r.transform.parent.name=="GateStripes" || (mat && mat.name.StartsWith("WornSafetyPaint") && !r.name.StartsWith("Lip")))
                    r.enabled=false;
            }
            for(int i=6;i<=16;i++)
            {
                var anchor=targets[i].transform;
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
            FitWalls(course);
        }

        void FitWalls(Transform course)
        {
            var tile=kit["Bulkhead"];
            var batch=new List<CombineInstance>();
            void Flush()
            {
                if(batch.Count==0)return;
                var mesh=new Mesh { name="Riveted wall panels",indexFormat=UnityEngine.Rendering.IndexFormat.UInt32 };
                var layers=new List<CombineInstance>();
                for(int i=0;i<tile.subMeshCount;i++)
                {
                    var pieces=batch.ToArray();
                    for(int j=0;j<pieces.Length;j++)pieces[j].subMeshIndex=i;
                    var layer=new Mesh {indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
                    layer.CombineMeshes(pieces);
                    layers.Add(new CombineInstance {mesh=layer,transform=Matrix4x4.identity});
                }
                mesh.CombineMeshes(layers.ToArray(),false);
                foreach(var layer in layers) Destroy(layer.mesh);
                owned.Add(mesh);
                Part("Bulkhead",course).GetComponent<MeshFilter>().sharedMesh=mesh;
                batch.Clear();
            }
            foreach(var box in course.GetComponentsInChildren<BoxCollider>())
            {
                if(!box.enabled || box.isTrigger || box.transform==shutter || box.transform==teamGate ||
                    (box.name!="Collision" && box.name!="Switchback extension" && box.name!="OuterWall")) continue;
                var b=box.bounds;
                bool alongX=b.size.x>b.size.z;
                float width=Mathf.Max(b.size.x,b.size.z), thickness=Mathf.Min(b.size.x,b.size.z);
                if(b.size.y<3 || width<1.6f || thickness>.45f || b.center.y>2.1f) continue;
                int n=Mathf.CeilToInt(width/2.6f);
                for(int j=0;j<n;j++)
                {
                    var p=b.center+(alongX?Vector3.right:Vector3.forward)*width*((j+.5f)/n-.5f);
                    var rot=Quaternion.Euler(0,alongX?0:90,0);
                    foreach(int side in new[]{-1,1})
                    {
                        var offset=rot*Vector3.forward*(side*thickness*.5f);
                        batch.Add(new CombineInstance {mesh=tile,transform=course.worldToLocalMatrix*
                            Matrix4x4.TRS(p+offset,rot,new Vector3(width/n/2,b.size.y/3.6f,.6f))});
                    }
                }
                if(batch.Count>=24) Flush();
            }
            Flush();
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
