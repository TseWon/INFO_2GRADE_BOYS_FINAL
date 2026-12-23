using UnityEngine;
using UnityEditor;
using System.IO;
namespace FacilityEscape.Editor
{
    public static class RescueWinchBuilder
    {
        const string Dir="Assets/MultiplayerPrototype/RescueWinch/";
        public static string Install()
        {
            var root=GameObject.Find("MultiEscapePrototype/08_Campaign/03_Pursuit").transform;
            if(Application.isPlaying || root.gameObject.scene.isDirty || root.Find("RescueWinch"))return "busy";
            if(!AssetDatabase.IsValidFolder(Dir.TrimEnd('/')))AssetDatabase.CreateFolder("Assets/MultiplayerPrototype","RescueWinch");
            using(var file=File.OpenRead("Tools/RescueWinch.bytes"))
            using(var reader=new BinaryReader(file))
            while(file.Position<file.Length)
            {
                var mesh=FixtureImporter.ReadMesh(reader);
                AssetDatabase.CreateAsset(mesh,Dir+mesh.name+".asset");
            }
            var colors=new[]{new Color(.13f,.15f,.17f),new Color(.52f,.54f,.56f),new Color(.95f,.32f,.04f),new Color(.87f,.66f,.37f),new Color(.72f,.48f,.22f),new Color(.98f,.82f,.51f)};
            var mats=new Material[6];
            for(int i=0;i<6;i++)
            {
                var m=new Material(Shader.Find("Standard")){color=colors[i]};
                m.SetFloat("_Metallic",i<2?.66f:0);
                m.SetFloat("_Glossiness",i<3?.35f:.14f);
                if(i>=3){m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",colors[i]*.055f);}
                AssetDatabase.CreateAsset(m,Dir+"Winch"+i+".mat");
                mats[i]=m;
            }
            var winch=new GameObject("RescueWinch");
            void Part(string id,Vector3 position)
            {
                var part=new GameObject(id,typeof(MeshFilter),typeof(MeshRenderer));
                part.transform.SetParent(winch.transform,false);
                part.transform.localPosition=position;
                part.GetComponent<MeshFilter>().sharedMesh=AssetDatabase.LoadAssetAtPath<Mesh>(Dir+id+".asset");
                part.GetComponent<MeshRenderer>().sharedMaterials=id=="Drum"?mats:id=="Hawser"?new[]{mats[3],mats[4],mats[5]}:new[]{mats[0],mats[1],mats[2]};
            }
            Part("Bracket",Vector3.zero);
            Part("Drum",Vector3.zero);
            for(int i=0;i<10;i++)
            {
                Part("Hawser",new Vector3(.145f,-i*.25f,-.159f));
                if(i>0)winch.transform.GetChild(i+2).gameObject.SetActive(false);
            }
            Part("Eye",new Vector3(.145f,-.25f,-.159f));
            var prefab=PrefabUtility.SaveAsPrefabAsset(winch,Dir+"RescueWinch.prefab");
            Object.DestroyImmediate(winch);
            if(!prefab)return "failed";
            var instance=(GameObject)PrefabUtility.InstantiatePrefab(prefab,root);
            instance.transform.position=new Vector3(-36.38f,2.85f,51.79f);
            PrefabUtility.RecordPrefabInstancePropertyModifications(instance.transform);
            Undo.RegisterCreatedObjectUndo(instance,"Fit winch");
            var old=root.Find("RescueRope");
            if(old)Undo.DestroyObjectImmediate(old.gameObject);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(root.gameObject.scene);
            return "installed";
        }
    }
}
