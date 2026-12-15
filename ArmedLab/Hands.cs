using UnityEngine;
using System.Linq;
public class Hands{
public static string Run(){
var q=Object.FindAnyObjectByType<CarryStage>();var s=q.actor.GetComponentInChildren<SkinnedMeshRenderer>();var m=s.sharedMesh;var v=m.vertices;var w=m.boneWeights;string log="";
foreach(var b in new[]{HumanBodyBones.LeftHand,HumanBodyBones.RightHand}){var h=q.actor.GetBoneTransform(b);int k=System.Array.IndexOf(s.bones,h);var mat=m.bindposes[k];var bounds=new Bounds();for(int j=0;j<v.Length;j++)if(w[j].boneIndex0==k)bounds.Encapsulate(mat.MultiplyPoint3x4(v[j]));log+=b+" "+bounds.min.ToString("F4")+" "+bounds.max.ToString("F4")+" "+h.lossyScale+" "+h.right+" "+h.up+" "+h.forward;}
return log;}}
