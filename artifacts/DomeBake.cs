using UnityEngine;using UnityEditor;using System.Linq;using System.Collections.Generic;
public class DomeBake{public static string Main(){
var f=Object.FindObjectsByType<MeshFilter>().First(x=>x.name.Contains("Hexagonal glass dome panels"));
var m=Object.Instantiate(f.sharedMesh);var vs=m.vertices.Select(v=>f.transform.TransformPoint(v)).ToArray();
var q=new Vector3(-2.7f,11.2f,-55.25f);var tri=m.triangles;var keep=new List<int>();
for(int i=0;i<tri.Length;i+=3){
var d=(vs[tri[i]]+vs[tri[i+1]]+vs[tri[i+2]])/3-q;
float a=Mathf.Atan2(d.y,d.x);
if(d.magnitude<2.34f+.27f*Mathf.Sin(11*a)+.19f*Mathf.Cos(17*a))continue;
keep.AddRange(new[]{tri[i],tri[i+1],tri[i+2]});}
m.triangles=keep.ToArray();m.name="Breached dome";
AssetDatabase.CreateAsset(m,"Assets/Festival/Resources/D9/BreachedDome.asset");
AssetDatabase.SaveAssets();return "removed="+(tri.Length-keep.Count)/3;}}
