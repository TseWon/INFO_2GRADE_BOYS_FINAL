using UnityEngine;
using UnityEditor;
using System.Linq;
public class Measure{
public static string Run(){
var q=Object.FindAnyObjectByType<DirectStage>();var a=q.actor;var stable=a.runtimeAnimatorController;
string s="";
foreach(var c in new[]{AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/DirectRigQA/Review.controller"),stable}){
a.runtimeAnimatorController=c;a.Rebind();a.speed=1;
for(int i=0;i<2;i++){
q.Select(i);var skin=a.GetComponentInChildren<SkinnedMeshRenderer>();var m=new Mesh();
var bones=new[]{3,4}.Select(k=>a.GetBoneTransform((HumanBodyBones)k)).ToArray();
var old=bones.Select(t=>t.localRotation).ToArray();float peak=0,lo=99,hi=-99;
for(int j=0;j<64;j++){
a.Update(1f/30);
for(int k=0;k<2;k++){var r=bones[k].localRotation;peak=Mathf.Max(peak,Quaternion.Angle(old[k],r));old[k]=r;}
skin.BakeMesh(m);float y=m.vertices.Min(v=>skin.transform.TransformPoint(v).y);lo=Mathf.Min(lo,y);hi=Mathf.Max(hi,y);}
Object.DestroyImmediate(m);s+=c.name+" "+i+" peak "+peak+" y "+lo+" "+hi+"\n";}}
q.Select(0);return s;}}
