using UnityEngine;
using UnityEditor;
using System.Linq;
public class QAProbe{
public static string Run(){
var q=Object.FindAnyObjectByType<ArmedStage>();
if(!q)return "no scene";
if(!Application.isPlaying){EditorApplication.EnterPlaymode();return "start";}
var a=q.actor;string s="human "+a.isHuman+" "+a.avatar.isValid;
var skin=a.GetComponentInChildren<SkinnedMeshRenderer>();var mesh=new Mesh();
var refs=new Quaternion[2,32,6];
for(int i=0;i<4;i++){
q.Select(i);float delta=0,min=99,max=-99,gap=0;
for(int j=0;j<32;j++){
a.Update(a.GetCurrentAnimatorStateInfo(0).length/30);q.Follow();
for(int k=0;k<6;k++){
var rot=a.GetBoneTransform((HumanBodyBones)(k+1)).localRotation;
if(i<2)refs[i,j,k]=rot;else delta=Mathf.Max(delta,Quaternion.Angle(rot,refs[i-2,j,k]));}
skin.BakeMesh(mesh);float y=mesh.vertices.Min(v=>skin.transform.TransformPoint(v).y);min=Mathf.Min(min,y);max=Mathf.Max(max,y);
if(i>1)foreach(var b in new[]{HumanBodyBones.LeftHand,HumanBodyBones.RightHand}){var p=a.GetBoneTransform(b).position;gap=Mathf.Max(gap,Vector3.Distance(p,q.prop.GetComponentInChildren<Renderer>().bounds.ClosestPoint(p)));}
}
var state=a.GetCurrentAnimatorStateInfo(0);
s+="\n"+i+" "+state.IsName(ArmedStage.Names[i])+" "+state.loop+" "+state.normalizedTime+" lower "+delta+" y "+min+" "+max+" gap "+gap;}
Object.DestroyImmediate(mesh);q.Select(2);q.Follow();return s;}}
