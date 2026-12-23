using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// Bake once in the editor. The runtime only skins the finished window mesh.
public static class SoldierWindowMesh
{
    [MenuItem("Tools/Hollow Creek/Rebuild window soldier")]
    public static void Build()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Characters/USSoldier/USSoldierPlayerVisual.prefab");
        var source = prefab.GetComponentInChildren<SkinnedMeshRenderer>(true).sharedMesh;
        var positions = new List<Vector3>();
        var normals = new List<Vector3>();
        var uv = new List<Vector2>();
        var bones = new List<Vector4>();
        var weights = new List<Vector4>();
        var colors = new List<Color32>();
        var triangles = new List<int>();
        var vertices = source.vertices;
        var tex = source.uv;
        var ns = source.normals;
        var skin = source.boneWeights;
        var remap = new int[vertices.Length];
        var cells = new Dictionary<(Vector3Int,Vector2Int,int),int>();
        // The FBX is in centimetre-scaled, Z-up coordinates. Keep UV seams at material boundaries.
        for (int i=0;i<vertices.Length;i++)
        {
            var v=vertices[i];
            var w=skin[i];
            float step=v.z>.0148f ? .0023f : v.z>.0105f ? .006f : .009f;
            var key=(Vector3Int.RoundToInt(v*(100/step)),Vector2Int.RoundToInt(tex[i]*64),w.boneIndex0);
            if (cells.TryGetValue(key,out int id))
            {
                remap[i]=id;
                normals[id]+=ns[i];
                continue;
            }
            cells.Add(key,positions.Count);
            remap[i]=positions.Count;
            positions.Add(v);
            normals.Add(ns[i]);
            uv.Add(tex[i]);
            colors.Add(new Color32(0,0,0,0));
            // Blend the sleeve into the shoulder instead of pulling the vest with the elbow.
            int arm=v.x>0 ? 6 : 10;
            float x=Mathf.Abs(v.x)*100, y=v.z*100;
            if (y>.77f && y<1.52f && x>.19f && x>.19f+(1.42f-y)*.32f)
            {
                float shoulder=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.19f,.29f,x));
                float elbow=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.31f,.39f,x));
                bones.Add(new Vector4(2,arm,arm+1,0));
                weights.Add(new Vector4(1-shoulder,shoulder-elbow,elbow,0));
            }
            else
            {
                bones.Add(new Vector4(w.boneIndex0,w.boneIndex1,w.boneIndex2,w.boneIndex3));
                weights.Add(new Vector4(w.weight0,w.weight1,w.weight2,w.weight3));
            }
        }
        var indices=source.triangles;
        for(int i=0;i<indices.Length;i+=3)
        {
            int a=remap[indices[i]],b=remap[indices[i+1]],c=remap[indices[i+2]];
            if(a==b||a==c||b==c) continue;
            triangles.Add(a); triangles.Add(b); triangles.Add(c);
        }
        for(int i=0;i<normals.Count;i++) normals[i]=normals[i].normalized;

        // Bevelled shells in bind-pose metres. Alpha identifies rubber, lens, metal and webbing.
        void Shell(int bone,float x,float y,float z,float rx,float ry,float depth,float yaw,Color32 finish,float shape=.5f)
        {
            int start=positions.Count;
            const int sides=32;
            var rot=Quaternion.Euler(0,yaw,0);
            float Curve(float f)=>Mathf.Sign(f)*Mathf.Pow(Mathf.Abs(f),shape);
            for(int ring=0;ring<=4;ring++)
            {
                float scale=ring==0?.92f:ring==1?1:ring==2?.96f:ring==3?.81f:0;
                float dz=ring==0?-1:ring==1?0:ring==2?.68f:ring==3?.93f:1;
                for(int j=0;j<sides;j++)
                {
                    float angle=j*Mathf.PI*2/sides;
                    float u=Curve(Mathf.Cos(angle)),v=Curve(Mathf.Sin(angle));
                    var p=new Vector3(x,y,z)+rot*new Vector3(rx*u*scale,ry*v*scale,depth*dz);
                    var n=rot*new Vector3(CurveNormal(u),CurveNormal(v),ring<2?0:ring==2?.8f:4).normalized;
                    if(ring==4)n=rot*Vector3.forward;
                    positions.Add(new Vector3(p.x,-p.z,p.y)*.01f);
                    normals.Add(new Vector3(n.x,-n.z,n.y));
                    uv.Add(new Vector2(u,v)*scale);
                    bones.Add(new Vector4(bone,0,0,0));
                    weights.Add(new Vector4(1,0,0,0));
                    colors.Add(finish);
                    if(ring==0)continue;
                    int a=start+(ring-1)*sides+j,b=start+(ring-1)*sides+(j+1)%sides;
                    triangles.Add(a);triangles.Add(b);triangles.Add(a+sides);
                    if(ring!=4){triangles.Add(b);triangles.Add(b+sides);triangles.Add(a+sides);}
                }
            }
            float CurveNormal(float f)=>Mathf.Sign(f)*Mathf.Pow(Mathf.Abs(f),2/shape-1);
        }
        var rubber=new Color32(37,41,40,50);
        var alloy=new Color32(86,89,80,150);
        var lens=new Color32(27,43,49,100);
        var strap=new Color32(99,94,72,210);
        foreach(int side in new[]{-1,1})
        {
            float s=side;
            Shell(4,.042f*s,1.616f,.165f,.043f,.031f,.013f,19*s,rubber,.68f);
            Shell(4,.045f*s,1.616f,.176f,.037f,.025f,.008f,19*s,lens,.71f);
            Shell(4,.087f*s,1.618f,.144f,.008f,.012f,.006f,28*s,alloy);
            Shell(4,.048f*s,1.554f,.165f,.022f,.023f,.014f,30*s,rubber,.95f);
            for(int j=-2;j<=2;j++)
                Shell(4,.055f*s,1.554f+j*.006f,.178f,.014f,.0014f,.002f,30*s,alloy);
            Shell(2,.108f*s,1.354f,.178f,.018f,.057f,.006f,9*s,strap,.24f);
            Shell(2,.108f*s,1.355f,.184f,.022f,.023f,.006f,9*s,rubber,.25f);
            Shell(2,.108f*s,1.355f,.19f,.015f,.012f,.003f,9*s,strap,.25f);
            Shell(2,.108f*s,1.355f,.194f,.018f,.003f,.002f,9*s,alloy);
        }
        Shell(4,0,1.625f,.176f,.014f,.006f,.007f,0,rubber);
        Shell(4,0,1.559f,.177f,.026f,.029f,.011f,0,alloy,1);
        Shell(4,0,1.559f,.185f,.021f,.024f,.006f,0,rubber,1);
        for(int j=-2;j<=2;j++)
            Shell(4,0,1.559f+j*.006f,.191f,.016f,.0013f,.001f,0,alloy);
        for(int j=-1;j<=1;j++)
        {
            float x=j*.082f;
            Shell(2,x,1.204f,.254f,.013f,.048f,.005f,0,strap,.21f);
            Shell(2,x,1.183f,.26f,.006f,.006f,.002f,0,rubber,1);
        }
        // Reserve matrix 19 for the equipment. Weld the small hardware into a single silhouette.
        var gun=Resources.Load<GameObject>("D9/Reviewed/Carbine").GetComponentInChildren<MeshFilter>().sharedMesh;
        var gv=gun.vertices;
        var gn=gun.normals;
        var gt=gun.uv;
        var gi=gun.triangles;
        var center=gun.bounds.center;
        var map=new Dictionary<Vector3Int,int>();
        var rotation=Quaternion.Euler(12,-140,0);
        for(int i=0;i<gv.Length;i++)
        {
            var key=Vector3Int.RoundToInt((gv[i]-center)*160);
            if(!map.TryGetValue(key,out int id))
            {
                id=positions.Count;
                map.Add(key,id);
                var p=Quaternion.AngleAxis(12,Vector3.right)*(rotation*((gv[i]-center)*.75f))+new Vector3(.04f,1.28f,.36f);
                var n=Quaternion.AngleAxis(12,Vector3.right)*(rotation*gn[i]);
                positions.Add(new Vector3(p.x,-p.z,p.y)*.01f);
                normals.Add(new Vector3(n.x,-n.z,n.y));
                uv.Add(gt[i]);
                bones.Add(new Vector4(19,0,0,0));
                weights.Add(new Vector4(1,0,0,0));
                colors.Add(new Color32(0,0,0,255));
            }
            remap[i]=id;
        }
        for(int i=0;i<gi.Length;i+=3)
        {
            int a=remap[gi[i]],b=remap[gi[i+1]],c=remap[gi[i+2]];
            if(a==b||a==c||b==c) continue;
            triangles.Add(a);triangles.Add(b);triangles.Add(c);
        }
        const string path="Assets/Resources/WindowSoldier.asset";
        var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(!mesh) {mesh=new Mesh {name="WindowSoldier"};AssetDatabase.CreateAsset(mesh,path);}
        mesh.Clear();
        mesh.indexFormat=positions.Count>65535?IndexFormat.UInt32:IndexFormat.UInt16;
        mesh.SetVertices(positions);mesh.SetNormals(normals);mesh.SetColors(colors);
        mesh.SetUVs(0,uv);mesh.SetUVs(1,bones);mesh.SetUVs(2,weights);
        mesh.bindposes=source.bindposes;
        mesh.SetTriangles(triangles,0);
        mesh.Optimize();
        EditorUtility.SetDirty(mesh);
        AssetDatabase.SaveAssetIfDirty(mesh);
    }
}
