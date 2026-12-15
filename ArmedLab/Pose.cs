using UnityEngine;
using UnityEditor;
public class Pose{
public static string Run(){
var q=Object.FindAnyObjectByType<CarryStage>();var s=q.actor.GetComponentInChildren<SkinnedMeshRenderer>();var m=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/DirectRigQA/Miller.fbx").GetComponentInChildren<SkinnedMeshRenderer>().sharedMesh);var v=m.vertices;var w=m.boneWeights;
foreach(bool left in new[]{true,false}){
var h=q.actor.GetBoneTransform(left?HumanBodyBones.LeftHand:HumanBodyBones.RightHand);int k=System.Array.IndexOf(s.bones,h);var mat=m.bindposes[k];var inv=mat.inverse;
for(int j=0;j<v.Length;j++)if(w[j].boneIndex0==k){
var p=mat.MultiplyPoint3x4(v[j]);if(p.z>.025f)p.z=.025f+(p.z-.025f)*.23f;float t=Mathf.Max(0,p.y-.108f);float a=t/.043f;float side=left?-1:1;
float radius=Mathf.Max(.016f,.043f-side*p.x);
p.x=side*(.043f-radius*Mathf.Cos(a));p.y=p.y-t+radius*Mathf.Sin(a);
v[j]=inv.MultiplyPoint3x4(p);}
}
m.vertices=v;m.RecalculateNormals();m.RecalculateTangents();EditorUtility.CopySerialized(m,q.gloves);EditorUtility.SetDirty(q.gloves);AssetDatabase.SaveAssetIfDirty(q.gloves);s.sharedMesh=q.gloves;return "done";}}


