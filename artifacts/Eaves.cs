using UnityEngine;using UnityEditor.SceneManagement;using System.Linq;
public class Eaves{public static string Main(){
if(Application.isPlaying||UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty)return "busy";
var s=EditorSceneManager.OpenScene("Assets/Scene/SoloScene1.unity");string t="";
foreach(var f in s.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<MeshFilter>(true)).Where(f=>f.name.StartsWith("Command_Access__Roofs"))){
var m=f.sharedMesh;var v=m.vertices.Select(p=>f.transform.TransformPoint(p)).ToArray();var tri=m.triangles;
t+=f.name+" ";
foreach(float x in new[]{-6f,-5.4f,-4.4f,-4f,-3.4f,-3f,-2.5f}) {
float y=0;
for(int i=0;i<tri.Length;i+=3){
var a=v[tri[i]];var b=v[tri[i+1]];var c=v[tri[i+2]];
var plane=new Plane(a,b,c);var ray=new Ray(new Vector3(x,10,-61.22f),Vector3.down);
if(!plane.Raycast(ray,out var d))continue;var p=ray.GetPoint(d);
if(Vector3.Dot(Vector3.Cross(b-a,p-a),plane.normal)>=0&&Vector3.Dot(Vector3.Cross(c-b,p-b),plane.normal)>=0&&Vector3.Dot(Vector3.Cross(a-c,p-c),plane.normal)>=0)y=Mathf.Max(y,p.y);}
t+=x+"="+y+" ";}}
return t;}}
