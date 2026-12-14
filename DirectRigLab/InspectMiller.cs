using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using System.Linq;
public static class InspectMiller{
 public static string Run(){
 const string dir="Assets/SwiftQA/";
 var sc=EditorSceneManager.OpenPreviewScene("Assets/Scene/SoloScene1.unity");
try{
var a=sc.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Animator>(true)).First(x=>x.isHuman && x.GetComponentsInParent<Transform>(true).Any(t=>t.name.StartsWith("Miller")));
var r=a.GetComponentInChildren<SkinnedMeshRenderer>(true);
var m=r.sharedMesh;
return AssetDatabase.GetAssetPath(m)+" "+AssetDatabase.GetAssetPath(a.avatar)+" valid "+a.avatar.isValid+" "+r.rootBone.name+" "+r.bones.Length+" "+m.vertexCount+" "+m.triangles.Length/3+" sub "+m.subMeshCount+" unweighted "+m.boneWeights.Count(w=>w.weight0==0)+" "+string.Join(",",r.bones.Take(22).Select(b=>b.name+" "+a.transform.InverseTransformPoint(b.position)));
}finally{EditorSceneManager.ClosePreviewScene(sc);}
}}
