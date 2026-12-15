using UnityEngine;
using UnityEditor;
using System.Linq;
using System.Collections.Generic;
public class ArmsD9{
public static string Run(){
AssetDatabase.Refresh();
var s=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/DirectRigQA/Miller.fbx").GetComponentInChildren<SkinnedMeshRenderer>();
var m=AssetDatabase.LoadAssetAtPath<Mesh>("Assets/CarryQA/Wrap.asset");
var v=m.vertices;var w=m.boneWeights;var t=m.triangles;var uv=m.uv;string log="";
foreach(var side in new[]{"Left","Right"}){
int hand=System.Array.FindIndex(s.bones,x=>x.name==side+"Hand"), fore=System.Array.FindIndex(s.bones,x=>x.name==side+"ForeArm");
var mat=m.bindposes[hand];var indices=new Dictionary<int,int>();var points=new List<Vector3>();var faces=new List<int>();var tex=new List<Vector2>();
bool Keep(int i)=>w[i].boneIndex0==hand||w[i].boneIndex0==fore;
for(int i=0;i<t.Length;i+=3){
if(!Keep(t[i])||!Keep(t[i+1])||!Keep(t[i+2]))continue;
for(int j=i;j<i+3;j++){int k=t[j];if(!indices.ContainsKey(k)){indices[k]=points.Count;points.Add(mat.MultiplyPoint3x4(v[k]));tex.Add(uv[k]);}faces.Add(indices[k]);}}
var arm=new Mesh();arm.SetVertices(points);arm.SetUVs(0,tex);arm.SetTriangles(faces,0);arm.RecalculateNormals();arm.RecalculateTangents();
log+=side+" "+arm.vertexCount+" "+arm.bounds;
AssetDatabase.CreateAsset(arm,"Assets/Festival/Resources/D9/"+side+".asset");
}
var material=new Material(AssetDatabase.LoadAssetAtPath<Material>("Assets/DirectRigQA/Miller.mat"));material.color=new Color(.6f,.62f,.46f);AssetDatabase.CreateAsset(material,"Assets/Festival/Resources/D9/Sleeve.mat");
return log;}}
