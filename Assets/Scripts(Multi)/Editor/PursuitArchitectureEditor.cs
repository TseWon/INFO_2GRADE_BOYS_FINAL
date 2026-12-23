using UnityEngine;
using UnityEditor;
using System.IO;

namespace FacilityEscape.Editor
{
    public static class PursuitArchitectureEditor
    {
        const string Folder="Assets/Resources/"+PursuitArchitecture.Folder;
        static void Store(Object item,string file)
        {
            var previous=AssetDatabase.LoadMainAssetAtPath(Folder+file);
            if(!previous) AssetDatabase.CreateAsset(item,Folder+file);
            else if(item is Mesh source && previous is Mesh mesh)
            {
                // Rebuild all vertex and index buffers after changing the panel topology.
                mesh.Clear(false);
                mesh.vertices=source.vertices;
                mesh.uv=source.uv;
                mesh.normals=source.normals;
                mesh.tangents=source.tangents;
                mesh.subMeshCount=source.subMeshCount;
                for(int i=0;i<source.subMeshCount;i++)mesh.SetTriangles(source.GetTriangles(i),i);
                mesh.RecalculateBounds();
                EditorUtility.SetDirty(mesh);
                Object.DestroyImmediate(source);
            }
            else {EditorUtility.CopySerialized(item,previous);Object.DestroyImmediate(item);}
        }
        public static void Import()
        {
            if(!AssetDatabase.IsValidFolder(Folder.TrimEnd('/')))
                AssetDatabase.CreateFolder("Assets/Resources/Foundry","Pursuit");
            var wear=new Texture2D(256,256,TextureFormat.RGBA32,true){name="Brushed patina",wrapMode=TextureWrapMode.Repeat};
            var random=new System.Random(256);
            for(int y=0;y<256;y++)
                for(int x=0;x<256;x++)
                {
                    float v=.68f+.19f*Mathf.PerlinNoise(x*.042f,y*.043f)+.09f*Mathf.PerlinNoise(x*.008f,y*.61f)+.08f*(float)random.NextDouble();
                    wear.SetPixel(x,y,new Color(v,v,v));
                }
            wear.Apply();
            Store(wear,"Patina.asset");
            var colors=new[]{new Color(.115f,.144f,.158f),new Color(.41f,.478f,.48f),
                new Color(.61f,.645f,.64f),new Color(.78f,.235f,.087f),new Color(.32f,.92f,.86f)};
            for(int i=0;i<colors.Length;i++)
            {
                var mat=new Material(Shader.Find("Standard")){name=PursuitArchitecture.Finishes[i],color=colors[i]};
                mat.SetFloat("_Metallic",i==2?.63f:.21f);
                mat.SetFloat("_Glossiness",i==2?.44f:.27f);
                if(i==4){mat.EnableKeyword("_EMISSION");mat.SetColor("_EmissionColor",colors[i]*.54f);}
                else mat.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+"Patina.asset");
                mat.enableInstancing=true;
                Store(mat,mat.name+".mat");
            }
            using var stream=File.OpenRead("Tools/PursuitArchitecture.bytes");
            using var reader=new BinaryReader(stream);
            AssetDatabase.StartAssetEditing();
            try
            {
                while(stream.Position<stream.Length)
                {
                    var mesh=FixtureImporter.ReadMesh(reader);
                    var uv=mesh.uv;
                    float tiles=mesh.name=="DeckHall"||mesh.name=="WallGallery"?7:2;
                    for(int i=0;i<uv.Length;i++)uv[i]*=tiles;
                    mesh.uv=uv;
                    Store(mesh,mesh.name+".asset");
                }
            }
            finally {AssetDatabase.StopAssetEditing();}
            AssetDatabase.SaveAssets();
        }
        static string Module(MeshRenderer r)
        {
            var p=r.bounds.center;
            var size=r.bounds.size;
            if(r.transform.parent.name=="Shell")
            {
                if(r.name=="Section0329")return "RoofDuct";
                if(r.name=="Section0321"||r.name=="Section0325")return "WallPortal";
                if(r.name=="Section0322"||r.name=="Section0323"||r.name=="Section0326"||r.name=="Section0327")return "WallCheek";
                if(r.name=="Section0393")return "DeckHall";
                if(r.name=="Section0394")return null;
                if(size.y>3.5f && Mathf.Max(size.x,size.z)>2.9f)
                {
                    if(size.z>20)return "WallGallery";
                    if(size.x>9)return "WallEnd";
                    if(size.x>2.9f&&size.x<3.1f)return "WallReturn";
                    return size.x>size.z?"WallCross":"WallSide";
                }
                if(size.x<3.99f||size.z<3.99f)return null;
                bool cross=(Mathf.Abs(p.z-38)<.1f && p.x<0) || Mathf.Abs(p.x+16)<.1f;
                bool turn=Mathf.Abs(p.z-38)<.1f && (Mathf.Abs(p.x)<.1f||Mathf.Abs(p.x+36)<.1f||Mathf.Abs(p.x+12)<.1f||Mathf.Abs(p.x+20)<.1f);
                if(p.y<0)return turn?"DeckTurn":cross?"DeckCross":"DeckRun";
                return cross?"RoofCross":"RoofRun";
            }
            return r.name switch {
                "UpperSide"=>"WallVaultSide","UpperFront" or "UpperBack"=>"WallVaultEnd",
                "RaisedCeiling"=>"RoofVault","CeilingBefore" or "CeilingAfter"=>"RoofHall",
                "Reinforced wall"=>"WallExit","Header"=>"WallHeader","BoostWall"=>"WallClimb",
                _=>null
            };
        }
        public static string Apply()
        {
            var root=GameObject.Find("MultiEscapePrototype/08_Campaign/03_Pursuit").transform;
            if(Application.isPlaying || root.gameObject.scene.isDirty)return "Scene busy";
            int n=0;
            Undo.IncrementCurrentGroup();
            int group=Undo.GetCurrentGroup();
            const string label="Align pursuit architecture";
            foreach(var r in root.GetComponentsInChildren<MeshRenderer>())
            {
                if(!r.enabled)continue;
                var t=r.transform;
                if(r.name=="Section0394"||r.name=="Bulkhead"&&t.parent.name=="Exit surround")
                {
                    Undo.RecordObject(r,label);
                    r.enabled=false;
                    continue;
                }
                string id=Module(r);
                if(id==null)continue;
                var mf=r.GetComponent<MeshFilter>();
                if(AssetDatabase.GetAssetPath(mf.sharedMesh).StartsWith(Folder))continue;
                Undo.RecordObjects(new Object[]{mf,r,t},label);
                if(t.parent.name=="Shell")
                {
                    var b=r.bounds;
                    float yaw=id!="DeckTurn"?0:b.center.x < -30 ? 180 : Mathf.Abs(b.center.x+12)<.1f ? -90 : 0;
                    t.SetPositionAndRotation(b.center,Quaternion.Euler(0,yaw,0));
                    t.localScale=b.size;
                }
                if(t.name=="CeilingBefore")
                {
                    // The original ceiling ran through the last corner. Keep its collider unchanged in world space.
                    var box=r.GetComponent<BoxCollider>();
                    Undo.RecordObject(box,label);
                    var b=box.bounds;
                    t.position=new Vector3(t.position.x,t.position.y,44.5f);
                    t.localScale=new Vector3(10,.2f,9);
                    box.center=t.InverseTransformPoint(b.center);
                    box.size=t.InverseTransformVector(b.size);
                }
                PursuitArchitecture.Fit(r.gameObject,id);
                PrefabUtility.RecordPrefabInstancePropertyModifications(t);
                PrefabUtility.RecordPrefabInstancePropertyModifications(r);
                PrefabUtility.RecordPrefabInstancePropertyModifications(mf);
                n++;
            }
            Undo.CollapseUndoOperations(group);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(root.gameObject.scene);
            return n+" modules";
        }
    }
}
