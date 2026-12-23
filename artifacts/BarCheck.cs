using UnityEngine;using UnityEditor;using System.IO;using HollowCreek;using Unity.Collections;public static class BarCheck {public static string Main(){var flags=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.Instance;
var t=typeof(HollowCreekCampaign).GetNestedType("GrilleBars",flags);
if(t==null)return "not loaded";
var mesh=new Mesh();try{
var obj=System.Activator.CreateInstance(t,new object[]{mesh});
var bend=t.GetMethod("Bend");var report="";
var rest=mesh.vertices;
foreach(float phase in new[]{0f,.45f,.9f,1.35f,1.8f,2.25f,2.7f}){
bend.Invoke(obj,new object[]{phase,Mathf.Sin(Mathf.PI*Mathf.Repeat(phase,.9f)/.9f)});
var v=mesh.vertices;float shift=0,arc=0;
for(int i=0;i<v.Length;i++){if(i%264<8||i%264>=256)shift=Mathf.Max(shift,Vector3.Distance(rest[i],v[i]));arc=Mathf.Max(arc,Vector3.Distance(rest[i],v[i]));}
report+=phase+" tip="+shift+" max="+arc+"\n";}
return report;}finally{Object.DestroyImmediate(mesh);}}}
