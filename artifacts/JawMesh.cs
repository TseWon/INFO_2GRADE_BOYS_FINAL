using UnityEngine;using UnityEditor;using System.Linq;using System.Collections.Generic;
public static class JawMesh{ public static string Main(){
var model=Resources.Load<GameObject>("D9/Marrow/Marrow");
var r=model.GetComponentInChildren<SkinnedMeshRenderer>(true);var mesh=Object.Instantiate(r.sharedMesh);
var bones=r.bones;int head=System.Array.FindIndex(bones,b=>b.name=="Head"),jaw=System.Array.FindIndex(bones,b=>b.name=="Jaw");
var v=mesh.vertices;var bw=mesh.boneWeights;var mat=model.transform.worldToLocalMatrix*r.localToWorldMatrix;
var report=mesh.vertexCount+" "+v.Length+" "+bw.Length+" head="+model.transform.InverseTransformPoint(bones[head].position).ToString("F3")+" jaw="+model.transform.InverseTransformPoint(bones[jaw].position).ToString("F3");
for(int i=0,n=0;i<v.Length&&n<6;i++)if(bw[i].boneIndex0==jaw){report+=mat.MultiplyPoint3x4(v[i]).ToString("F3");n++;}
return report;}}