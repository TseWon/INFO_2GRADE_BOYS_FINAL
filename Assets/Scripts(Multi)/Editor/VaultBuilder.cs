using UnityEngine;
using UnityEditor;
using System.IO;

namespace FacilityEscape.Editor
{
    public static class VaultBuilder
    {
        const string Folder="Assets/MultiplayerPrototype/TwinVault/";
        public static string Install()
        {
            var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if(Application.isPlaying || scene.name!="MultiScene1")return "wrong scene";
            var root=GameObject.Find("MultiEscapePrototype").transform;
            var door=root.Find("06_Exit/ExitDoor_ReplaceVisual");
            if(door.Find("TwinVault"))return "Already installed";
            if(!AssetDatabase.IsValidFolder(Folder.TrimEnd('/')))
                AssetDatabase.CreateFolder("Assets/MultiplayerPrototype","TwinVault");
            using(var file=File.OpenRead("Tools/TwinVault.bytes"))
            using(var reader=new BinaryReader(file))
                while(file.Position<file.Length)
                {
                    var mesh=FixtureImporter.ReadMesh(reader);
                    AssetDatabase.CreateAsset(mesh,Folder+mesh.name+".asset");
                }
            var names=new[]{"Graphite","Blue steel","Nickel","Copper","Locked"};
            var colors=new[]{new Color(.09f,.112f,.128f),new Color(.29f,.37f,.39f),
                new Color(.55f,.55f,.52f),new Color(.72f,.29f,.1f),new Color(1,.012f,.006f)};
            var mats=new Material[5];
            for(int i=0;i<5;i++)
            {
                var m=new Material(Shader.Find("Standard")){name=names[i],color=colors[i]};
                m.SetFloat("_Metallic",i==4?0:.48f);
                m.SetFloat("_Glossiness",.34f);
                if(i==4){m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",colors[i]*1.65f);}
                mats[i]=m;AssetDatabase.CreateAsset(m,Folder+names[i]+".mat");
            }
            Transform Node(Transform parent,string id,Vector3 pos,bool model=false)
            {
                var t=new GameObject(id).transform;
                t.SetParent(parent,false);t.localPosition=pos;
                if(model)
                {
                    var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(Folder+id+".asset");
                    t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
                    var a=new Material[mesh.subMeshCount];
                    for(int i=0;i<a.Length;i++)a[i]=mats[id=="Signal"?4:i];
                    t.gameObject.AddComponent<MeshRenderer>().sharedMaterials=a;
                }
                return t;
            }
            var gate=Node(null,"TwinVault",Vector3.zero);
            foreach(int sign in new[]{-1,1})
            {
                var pivot=Node(gate,sign<0?"Left":"Right",Vector3.right*sign*1.19f);
                var leaf=Node(pivot,sign<0?"West":"East",Vector3.left*sign*.593f,true);
                leaf.gameObject.AddComponent<BoxCollider>().size=new Vector3(1.18f,3.06f,.21f);
                if(sign>0)continue;
                var latch=Node(pivot,"Escutcheon",new Vector3(1.19f,.035f,-.169f),true);
                Node(latch,"Signal",Vector3.back*.154f,true);
                Node(latch,"LockBody",Vector3.back*.185f,true);
                Node(latch,"Shackle",Vector3.back*.183f,true);
                var light=Node(latch,"Spill",Vector3.back*.45f).gameObject.AddComponent<Light>();
                light.type=LightType.Point;light.color=colors[4];light.range=2.8f;light.intensity=2.2f;
            }
            var prefab=PrefabUtility.SaveAsPrefabAsset(gate.gameObject,Folder+"TwinVault.prefab");
            Object.DestroyImmediate(gate.gameObject);
            if(!prefab)return "Prefab not created";
            Undo.IncrementCurrentGroup();
            int group=Undo.GetCurrentGroup();
            const string label="Install hinged puzzle door";
            foreach(var item in new[]{root.Find("05_ObserverWall"),root.Find("01_Room_ReplaceVisuals/WallRib_0")})
                if(item)Undo.DestroyObjectImmediate(item.gameObject);
            Undo.RecordObject(door,label);
            door.localScale=Vector3.one;
            Undo.DestroyObjectImmediate(door.GetComponent<BoxCollider>());
            Undo.DestroyObjectImmediate(door.GetComponent<MeshRenderer>());
            Undo.DestroyObjectImmediate(door.GetComponent<MeshFilter>());
            var instance=(GameObject)PrefabUtility.InstantiatePrefab(prefab,door);
            instance.transform.localPosition=Vector3.zero;
            instance.transform.localRotation=Quaternion.identity;
            Undo.RegisterCreatedObjectUndo(instance,label);
            Undo.CollapseUndoOperations(group);
            EditorSceneManagerMark(scene);
            return "installed";
        }
        static void EditorSceneManagerMark(UnityEngine.SceneManagement.Scene scene)
            => UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
    }
}
