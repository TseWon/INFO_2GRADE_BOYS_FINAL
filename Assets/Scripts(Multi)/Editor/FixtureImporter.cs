using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace FacilityEscape.Editor
{
    public static class FixtureImporter
    {
        const string Folder="Assets/Resources/Foundry/Fixtures/";
        static void Store(Object asset,string file)
        {
            var path=Folder+file;
            var old=AssetDatabase.LoadMainAssetAtPath(path);
            if(!old)AssetDatabase.CreateAsset(asset,path);
            else {EditorUtility.CopySerialized(asset,old);Object.DestroyImmediate(asset);}
        }
        public static void Import()
        {
            if(!AssetDatabase.IsValidFolder(Folder.TrimEnd('/')))
                AssetDatabase.CreateFolder("Assets/Resources/Foundry","Fixtures");
            using var stream=File.OpenRead("Tools/FacilityFixtures.bytes");
            using var reader=new BinaryReader(stream);
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach(string id in new[]{"Gunmetal","Machined"})
                {
                    var mat=new Material(Shader.Find("Standard")){name=id,color=id=="Gunmetal"?
                        new Color(.175f,.213f,.23f):new Color(.54f,.55f,.53f)};
                    mat.SetFloat("_Metallic",.54f);
                    mat.SetFloat("_Glossiness",.36f);
                    Store(mat,id+".mat");
                }
                while(stream.Position<stream.Length)
                {
                    var mesh=ReadMesh(reader);
                    Store(mesh,mesh.name+".asset");
                }
            }
            finally {AssetDatabase.StopAssetEditing();}
            AssetDatabase.SaveAssets();
        }
        internal static Mesh ReadMesh(BinaryReader reader)
        {
            string name=reader.ReadString();
            int faces=reader.ReadInt32();
            var v=new Vector3[faces*3];
            var uv=new Vector2[v.Length];
            var lists=new SortedDictionary<byte,List<int>>();
            for(int i=0;i<v.Length;i+=3)
            {
                byte index=reader.ReadByte();
                if(!lists.TryGetValue(index,out var list))lists[index]=list=new List<int>();
                for(int n=i;n<i+3;n++)
                {
                    v[n]=new Vector3(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());
                    list.Add(n);
                }
                var normal=Vector3.Cross(v[i+1]-v[i],v[i+2]-v[i]);
                float x=Mathf.Abs(normal.x),y=Mathf.Abs(normal.y),z=Mathf.Abs(normal.z);
                for(int n=i;n<i+3;n++)
                {
                    var p=v[n]+Vector3.one*.5f;
                    uv[n]=y>x && y>z?new Vector2(p.x,p.z):x>z?new Vector2(p.z,p.y):new Vector2(p.x,p.y);
                }
            }
            var mesh=new Mesh{name=name,vertices=v,uv=uv,subMeshCount=lists.Count};
            int slot=0;
            foreach(var list in lists.Values)mesh.SetTriangles(list,slot++);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            return mesh;
        }
        static string SelectMesh(Transform t,string shape)
        {
            string n=t.name;
            if(n.StartsWith("Interact_"))return n=="Interact_3"||n=="Interact_4"||n=="Interact_5"?"Keypad":"Display";
            if(n.StartsWith("WallRib")||n.StartsWith("Headband"))return "Strut";
            if(n.StartsWith("FloorSeam"))return "Track";
            if(n.StartsWith("EarCup")||n.StartsWith("EarSeal"))return "Earpad";
            if(n.Contains("Ceiling")&&n!="CeilingLamp"&&n!="CeilingPipe")return "Soffit";
            if(n.Contains("Wall")||n.StartsWith("Upper")||n.StartsWith("Front")||n.StartsWith("Corridor")&&n!="CorridorFloor")
                return t.localScale.x>t.localScale.z?"WallFront":"WallSide";
            return n switch {
                "Floor" or "CorridorFloor"=>"Deck",
                "EvidenceExit" or "ExitDoor_ReplaceVisual"=>"SecurityDoor",
                "EvidenceTable"=>"Worktop","TableLeg"=>"LegPost",
                "StorageCabinet"=>"Locker","Drawer"=>"Drawer",
                "AirVentSlat"=>"DuctBlade","CeilingPipe"=>"ServicePipe","PipeBracket"=>"Collar",
                "OverheadStrip" or "CeilingLamp"=>"Fixture",
                "HelmetMount_Extension" or "ArmrestConsoleSupport" or "Anchor"=>"Brace",
                "ExitLintel" or "Jamb" or "LinkJamb" or "Header" or "Lintel"=>"Frame",
                "Badge"=>"Badge","Post"=>"Strut","Mount" or "Pedestal"=>"SwitchBase",
                "Direction"=>"Marker","RopeRung"=>"Rung","Cylinder"=>"Cable",
                "Visor" or "Blindfold"=>"Pad","Head"=>"Head",
                _=>shape=="Cylinder"?"Spindle":shape=="Sphere"?"Button":"Plate"
            };
        }

        public static string Apply()
        {
            if(Application.isPlaying)return "Stop play mode";
            var root=GameObject.Find("MultiEscapePrototype");
            if(!root || root.scene.name!="MultiScene1")return "Wrong scene";
            if(!Resources.Load<Mesh>(FacilityFixtures.Path+"Locker"))return "Import first";
            int count=0;
            Undo.IncrementCurrentGroup();
            const string title="Fit facility meshes";
            int group=Undo.GetCurrentGroup();
            foreach(var filter in root.GetComponentsInChildren<MeshFilter>(true))
            {
                var renderer=filter.GetComponent<MeshRenderer>();
                if(!renderer || !renderer.enabled || !filter.sharedMesh ||
                    !AssetDatabase.GetAssetPath(filter.sharedMesh).Contains("unity default resources"))continue;
                if(!filter.gameObject.activeInHierarchy && !filter.transform.IsChildOf(root.transform.Find("08_Campaign/03_Pursuit/RescueRope")) && !filter.name.StartsWith("Ear") && !filter.name.StartsWith("Headband") && filter.name!="Visor")continue;
                if(filter.transform.IsChildOf(root.transform.Find("08_Campaign/03_Pursuit/LegacyRoute_Disabled")))continue;
                var key=SelectMesh(filter.transform,filter.sharedMesh.name);
                Undo.RecordObject(filter,title);
                Undo.RecordObject(renderer,title);
                FacilityFixtures.Fit(filter.gameObject,key);
                PrefabUtility.RecordPrefabInstancePropertyModifications(filter);
                PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
                count++;
            }
            Undo.CollapseUndoOperations(group);
            if(count>0)UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(root.scene);
            return count+" meshes installed";
        }
    }
}
