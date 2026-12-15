using UnityEngine;
using UnityEditor;
public class Wrap{
public static string Run(){
if(Application.isPlaying)return "playing";var q=Object.FindAnyObjectByType<CarryStage>();var s=q.actor.GetComponentInChildren<SkinnedMeshRenderer>();var m=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/DirectRigQA/Miller.fbx").GetComponentInChildren<SkinnedMeshRenderer>().sharedMesh);var v=m.vertices;var w=m.boneWeights;
foreach(bool left in new[]{true,false}){
var h=q.actor.GetBoneTransform(left?HumanBodyBones.LeftHand:HumanBodyBones.RightHand);int k=System.Array.IndexOf(s.bones,h);var mat=m.bindposes[k];var inv=mat.inverse;
for(int j=0;j<v.Length;j++)if(w[j].boneIndex0==k){
var p=mat.MultiplyPoint3x4(v[j]);if(p.z>.025f)p.z=.025f+(p.z-.025f)*.23f;float t=Mathf.Max(0,p.y-.089f);float a=Mathf.Min(4.6f,t/(left?.031f:.030f));float side=left?-1:1;
float radius=Mathf.Max(.016f,.034f-side*p.x);
p.x=side*(.034f-radius*Mathf.Cos(a));p.y=p.y-t+radius*Mathf.Sin(a);
v[j]=inv.MultiplyPoint3x4(p);}
}
m.vertices=v;m.RecalculateNormals();m.RecalculateTangents();AssetDatabase.CreateAsset(m,"Assets/CarryQA/Wrap.asset");q.gloves=m;EditorUtility.SetDirty(q);UnityEditor.SceneManagement.EditorSceneManager.SaveScene(q.gameObject.scene);EditorApplication.EnterPlaymode();return "done";}}




