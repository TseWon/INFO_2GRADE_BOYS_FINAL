using UnityEngine;
using UnityEditor;
using System.Collections.Generic;

public static class BakeForecourt
{
    static float Oval(float x,float z,float w,float h)
    {
        return (Mathf.Sqrt(x*x/(w*w)+z*z/(h*h))-1)*Mathf.Min(w,h);
    }

    static float Relief(float x,float z,bool boot,float side)
    {
        float d;
        if(boot)
        {
            d=Mathf.Min(Oval(x,z-.105f,.124f,.194f),Oval(x,z+.197f,.102f,.111f));
            d=Mathf.Min(d,Oval(x-.031f*side,z+.062f,.066f,.117f));
        }
        else
        {
            d=Mathf.Min(Oval(x,z,.296f,.41f),Oval(x,z-.38f,.164f,.264f));
            for(int toe=-1;toe<=1;toe++)
            {
                float v=z+.42f-.11f*Mathf.Abs(toe);
                float u=x-toe*(.264f-.28f*v);
                d=Mathf.Min(d,Oval(u,v,.094f,.196f));
                d=Mathf.Min(d,Oval(u,v+.28f,.046f,.147f));
            }
        }
        float grain=Mathf.PerlinNoise(x*21+7,z*21+4);
        d+=(grain-.5f)*.025f;
        float depth=boot?.057f:.116f;
        if(boot && Mathf.Abs(x)>.022f && Mathf.Cos((z-Mathf.Abs(x)*.45f)*91)>.25f)depth-=.016f;
        float bank=Mathf.Max(0,1-Mathf.Abs(d-.04f)/.065f);
        return bank*bank*(boot?.026f:.045f)*(.6f+grain)-depth*Mathf.SmoothStep(0,1,Mathf.Clamp01(-d/(boot?.054f:.086f)));
    }

    [MenuItem("Tools/Signal Zero/Bake snow trail")]
    public static void Bake()
    {
        var source=AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Environment/SnowPlain/SoloClearedForecourt.asset");
        var vertices=new List<Vector3>(source.vertices);
        var uv=new List<Vector2>(source.uv);
        var cells=new Dictionary<Vector2Int,List<Vector4>>();
        for(int i=0;i<19;i++)
        {
            bool boot=i>=12;
            int j=boot?i-12:i;
            float side=j%2==0?1:-1;
            float z=boot?-99.4f+j*.98f:-96+j*2.78f;
            float x=boot?5.42f-j*.49f+side*.19f:3.9f-.153f*(z+96)+1.35f*Mathf.Sin(j*.71f)+side*.46f;
            float radius=boot?.42f:1.02f;
            for(int a=Mathf.FloorToInt((x-radius)/2.5f);a<=Mathf.FloorToInt((x+radius)/2.5f);a++)
            for(int b=Mathf.FloorToInt((z-radius)/2.5f);b<=Mathf.FloorToInt((z+radius)/2.5f);b++)
            {
                var key=new Vector2Int(a,b);
                if(!cells.ContainsKey(key))cells[key]=new List<Vector4>();
                cells[key].Add(new Vector4(x,z,boot?-.46f+side*.12f:-.12f+.3f*Mathf.Cos(j*.71f),boot?side:0));
            }
        }
        var tris=new List<int>();
        var src=source.triangles;
        for(int i=0;i<src.Length;i+=3)
        {
            var p=(vertices[src[i]]+vertices[src[i+1]]+vertices[src[i+2]])/7.5f;
            if(cells.ContainsKey(new Vector2Int(Mathf.FloorToInt(p.x),Mathf.FloorToInt(p.z))))continue;
            tris.Add(src[i]);tris.Add(src[i+1]);tris.Add(src[i+2]);
        }
        const int n=96;
        var indices=new Dictionary<Vector2Int,int>();
        foreach(var cell in cells)
        for(int j=0;j<=n;j++)
        for(int i=0;i<=n;i++)
        {
            var k=cell.Key*n+new Vector2Int(i,j);
            if(!indices.ContainsKey(k))
            {
                float x=k.x*2.5f/n,z=k.y*2.5f/n,y=0;
                foreach(var step in cell.Value)
                {
                    float dx=x-step.x,dz=z-step.y,c=Mathf.Cos(step.z),s=Mathf.Sin(step.z);
                    if(Mathf.Abs(dx)>1 || Mathf.Abs(dz)>1)continue;
                    y+=Relief(dx*c-dz*s,dz*c+dx*s,step.w!=0,step.w);
                }
                indices[k]=vertices.Count;
                vertices.Add(new Vector3(x,y,z));
                uv.Add(new Vector2(x/400+.5f,z/400+.5f));
            }
            if(i==0||j==0)continue;
            int a=indices[k-Vector2Int.one],b=indices[k-Vector2Int.right],c0=indices[k-Vector2Int.up],d=indices[k];
            tris.Add(a);tris.Add(b);tris.Add(d);tris.Add(a);tris.Add(d);tris.Add(c0);
        }
        var mesh=new Mesh{indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
        mesh.SetVertices(vertices);mesh.SetUVs(0,uv);mesh.SetTriangles(tris,0);
        mesh.RecalculateNormals();mesh.RecalculateTangents();
        const string path="Assets/Festival/Resources/D9/DriftTrail.asset";
        var existing=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(existing)EditorUtility.CopySerialized(mesh,existing);
        else AssetDatabase.CreateAsset(mesh,path);
        AssetDatabase.SaveAssetIfDirty(AssetDatabase.LoadAssetAtPath<Mesh>(path));
    }
}
