using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace FacilityEscape.Editor
{
    public static class PursuitSet
    {
        const string Folder="Assets/MultiplayerPrototype/Lockworks/";
        public static string Install()
        {
            if(Application.isPlaying) return "Stop Play Mode first";
            var course=GameObject.Find("MultiEscapePrototype/08_Campaign/03_Pursuit").transform;
            if(course.Find("Exit surround"))return "Already installed";
            if(!AssetDatabase.IsValidFolder(Folder.TrimEnd('/')))
                AssetDatabase.CreateFolder("Assets/MultiplayerPrototype","Lockworks");
            Undo.IncrementCurrentGroup();
            int group=Undo.GetCurrentGroup();
            const string title="Install pursuit hardware";
            Undo.SetCurrentGroupName(title);
            var renders=course.GetComponentsInChildren<MeshRenderer>();
            Material Surface(string id)=>renders.First(r=>r.sharedMaterial && r.sharedMaterial.name==id).sharedMaterial;
            var dark=Surface("BlackSteel");
            var steel=Surface("OxidizedSteel");
            var concrete=Surface("AgedConcrete");
            var temp=new GameObject("Mesh library");
            temp.SetActive(false);
            var library=temp.AddComponent<MultiEscapeCampaign>();
            const BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic;
            typeof(MultiEscapeCampaign).GetMethod("LoadKit",flags).Invoke(library,null);
            var copies=new Dictionary<Object,Object>();
            T Asset<T>(T source,string name) where T:Object
            {
                if(copies.TryGetValue(source,out var cached)) return (T)cached;
                var copy=Object.Instantiate(source);
                copy.name=name;
                AssetDatabase.CreateAsset(copy,AssetDatabase.GenerateUniqueAssetPath(Folder+name+(source is Mesh?".asset":".mat")));
                copies[source]=copy;
                return copy;
            }
            Transform Model(string name,Transform parent)
            {
                var tr=(Transform)typeof(MultiEscapeCampaign).GetMethod("Part",flags).Invoke(library,new object[]{name,parent});
                var mf=tr.GetComponent<MeshFilter>();
                mf.sharedMesh=Asset(mf.sharedMesh,name);
                var r=tr.GetComponent<MeshRenderer>();
                r.sharedMaterials=r.sharedMaterials.Select(m=>Asset(m,"Finish"+copies.Count)).ToArray();
                return tr;
            }
            Transform Box(Transform parent,string id,Vector3 p,Vector3 dimensions,Material m,bool solid=false)
            {
                var g=GameObject.CreatePrimitive(PrimitiveType.Cube);
                g.name=id;
                g.transform.SetParent(parent,false);
                g.transform.localPosition=p;
                g.transform.localScale=dimensions;
                g.GetComponent<Renderer>().sharedMaterial=m;
                if(!solid) Object.DestroyImmediate(g.GetComponent<Collider>());
                return g.transform;
            }
            void Hide(Renderer r){Undo.RecordObject(r,title);r.enabled=false;PrefabUtility.RecordPrefabInstancePropertyModifications(r);}
            var exit=new GameObject("Exit surround").transform;
            exit.SetParent(course,false);
            exit.position=new Vector3(-36,0,63.48f);
            Undo.RegisterCreatedObjectUndo(exit.gameObject,title);
            foreach(int sign in new[]{-1,1})
            {
                Box(exit,"Reinforced wall",new Vector3(3.1f*sign,1.8f,0),new Vector3(3.8f,3.6f,.3f),concrete,true);
                for(int i=0;i<2;i++)
                {
                    var panel=Model("Bulkhead",exit);
                    panel.localPosition=new Vector3(sign*(2.16f+1.87f*i),1.8f,-.157f);
                    panel.localScale=new Vector3(.949f,1,1);
                }
                Box(exit,"Jamb",new Vector3(1.27f*sign,1.56f,-.18f),new Vector3(.15f,3.12f,.27f),steel);
                for(int i=0;i<3;i++) Box(exit,"Anchor",new Vector3(1.27f*sign,.25f+i*1.28f,-.21f),new Vector3(.19f,.115f,.28f),dark);
            }
            Box(exit,"Header",new Vector3(0,3.35f,0),new Vector3(2.4f,.5f,.3f),concrete,true);
            Box(exit,"Lintel",new Vector3(0,3.16f,-.18f),new Vector3(2.75f,.17f,.28f),steel);
            var pipe=Object.Instantiate(Resources.Load<GameObject>("Foundry/Culvert"),course,false);
            pipe.name="Round culvert";
            pipe.transform.position=new Vector3(-16,.56f,30);
            foreach(var r in pipe.GetComponentsInChildren<MeshRenderer>())
                r.sharedMaterial=r.name.StartsWith("Face")?concrete:r.name.StartsWith("Lip")?steel:dark;
            Undo.RegisterCreatedObjectUndo(pipe,title);
            foreach(var r in renders)
                if(r.name=="Section0324"||r.name=="Section0328"||
                    (r.name.StartsWith("Section") && int.TryParse(r.name.Substring(7),out var k) && k>=330 && k<=339))
                    Hide(r);
            string[] ids={"InterlockA","InterlockB","BracePad","ClimbGrip","RopeWinch","ExitRelease","RelayA","RelayB","DecoyWest","DecoyEast"};
            foreach(var t in course.GetComponentsInChildren<MultiEscapeCampaignTarget>())
            {
                int i=t.action;
                if(i<7||i>16)continue;
                var go=new GameObject(ids[i-7]);
                var root=go.transform;
                var body=Model(i<=8?"Interlock":i<=11?"Hoist":i==12?"Release":i<=14?"Relay":"Beacon",root);
                body.name="Housing";
                body.localPosition=Vector3.back*(i==12?.34f:i<=8?.095f:.05f);
                if(i==11){body.localRotation=Quaternion.Euler(0,180,0);body.localPosition=Vector3.forward*.06f;}
                if(i==9){body.localRotation=Quaternion.Euler(90,0,0);body.localPosition=Vector3.up*.27f;}
                var cap=Model("Plunger",body);
                cap.localPosition=new Vector3(0,-.025f,-.207f);
                if(i==9)Box(root,"Pedestal",Vector3.down*.08f,new Vector3(.61f,.54f,.69f),dark);
                if(i==7||i==8)Box(root,"Post",new Vector3(0,-.78f,.05f),new Vector3(.21f,1.34f,.22f),steel);
                if(i>=13)Box(root,"Mount",new Vector3(0,0,.1f),new Vector3(.64f,.72f,.18f),dark);
                if(i==7||i==8||i==13||i==14)
                {
                    bool a=i==7||i==13;
                    Box(body,"Badge",new Vector3(0,.408f,-.04f),new Vector3(.62f,.18f,.12f),dark);
                    var label=new GameObject("Role").AddComponent<TextMesh>();
                    label.transform.SetParent(body,false);
                    label.transform.localPosition=new Vector3(0,.41f,-.105f);
                    label.anchor=TextAnchor.MiddleCenter;
                    label.alignment=TextAlignment.Center;
                    label.fontSize=80;
                    label.characterSize=.013f;
                    label.fontStyle=FontStyle.Bold;
                    label.text=a?"ONLY A":"ONLY B";
                    label.color=a?new Color(.35f,1,1):new Color(1,.65f,.27f);
                }
                var prefab=PrefabUtility.SaveAsPrefabAsset(go,Folder+go.name+".prefab");
                Object.DestroyImmediate(go);
                var instance=(GameObject)PrefabUtility.InstantiatePrefab(prefab,t.transform);
                instance.name="Station";
                instance.transform.localPosition=Vector3.zero;
                instance.transform.localRotation=Quaternion.identity;
                Undo.RegisterCreatedObjectUndo(instance,title);
                foreach(var r in t.GetComponentsInChildren<MeshRenderer>(true))
                    if(!r.transform.IsChildOf(instance.transform)) Hide(r);
            }
            foreach(var o in (List<Object>)typeof(MultiEscapeCampaign).GetField("owned",flags).GetValue(library)) Object.DestroyImmediate(o);
            Object.DestroyImmediate(temp);
            Undo.CollapseUndoOperations(group);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(course.gameObject.scene);
            return "Installed";
        }
    }
}
