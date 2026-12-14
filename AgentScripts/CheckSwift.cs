using UnityEngine;
using System.Linq;
public static class CheckSwift{
 public static string Run(){
 if(!Application.isPlaying)return "stopped";
 var q=Object.FindAnyObjectByType<SwiftStage>();
 var a=q.actor;
 var skin=a.GetComponentInChildren<SkinnedMeshRenderer>();
 var mesh=new Mesh();
 var bones=new[]{0,1,2,13,14,8}.Select(i=>a.GetBoneTransform((HumanBodyBones)i)).ToArray();
 string result="";
 for(int i=0;i<6;i++){
 q.Select(i);
 var r=bones.Select(t=>t.localRotation).ToArray();
 var max=new float[6];
 float height=0;
 for(int j=0;j<32;j++){
 a.Update(a.GetCurrentAnimatorStateInfo(0).length/30);
 skin.BakeMesh(mesh);
 height=Mathf.Max(height,mesh.bounds.size.y);
 for(int k=0;k<6;k++)max[k]=Mathf.Max(max[k],Quaternion.Angle(r[k],bones[k].localRotation));
 }
 var state=a.GetCurrentAnimatorStateInfo(0);
 result+=SwiftStage.Names[i]+" "+state.IsName(SwiftStage.Names[i])+" "+state.normalizedTime.ToString("F2")+" "+height.ToString("F2")+" "+string.Join(",",max.Select(x=>x.ToString("F1")))+"\n";
 }
 Object.DestroyImmediate(mesh);q.Select(0);return result;
 }
}
