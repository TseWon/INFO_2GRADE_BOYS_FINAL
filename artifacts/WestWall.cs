using UnityEngine;using UnityEditor.SceneManagement;using System.Linq;
public class WestWall{public static string Main(){
if(Application.isPlaying||UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty)return "busy";
var s=EditorSceneManager.OpenScene("Assets/Scene/SoloScene1.unity");string t="";
foreach(var f in s.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<MeshFilter>(true)).Where(f=>f.name.StartsWith("Command_Access__Shell"))){
var m=f.sharedMesh;var v=m.vertices.Select(p=>f.transform.TransformPoint(p)).ToArray();var tri=m.triangles;
t+=f.name+" ";
foreach(float x in new[]{-7.69f,-7.56f,-7.4f,-7.2f,-7f,-6.8f}) {
float y=0;
for(int i=0;i<tri.Length;i+=3){
var a=v[tri[i]];var b=v[tri[i+1]];var c=v[tri[i+2]];
var plane=new Plane(a,b,c);var ray=new Ray(new Vector3(x,2.18f,-67),Vector3.forward);
if(!plane.Raycast(ray,out var d))continue;var p=ray.GetPoint(d);
if(Vector3.Dot(Vector3.Cross(b-a,p-a),plane.normal)>=0&&Vector3.Dot(Vector3.Cross(c-b,p-b),plane.normal)>=0&&Vector3.Dot(Vector3.Cross(a-c,p-c),plane.normal)>=0)y=Mathf.Min(y,p.z);}
t+=x+"="+y+" ";}}
var r=Resources.Load<GameObject>("D9/Marrow/Marrow").GetComponentInChildren<SkinnedMeshRenderer>();var vtx=r.sharedMesh.vertices;var w=r.sharedMesh.boneWeights;int idx=System.Array.FindIndex(r.bones,b=>b.name=="ClawArm.Hand");var hand=r.bones[idx];var vs=vtx.Where((p,i)=>w[i].boneIndex0==idx).Select(p=>hand.InverseTransformPoint(r.transform.TransformPoint(p))).OrderByDescending(p=>p.sqrMagnitude).ToArray();return t+" dir="+vs.First().normalized+" mean="+vs.Take(250).Aggregate(Vector3.zero,(v,p)=>v+p).normalized+" L="+vs.First().magnitude+" shader="+Object.FindAnyObjectByType<HollowCreek.HollowCreekCampaign>().monster.GetComponentInChildren<SkinnedMeshRenderer>(true).sharedMaterial.shader.name;}}

