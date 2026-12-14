using UnityEngine;
using UnityEditor;
using System.Linq;
public static class Stride {
 public static string Run(){
 string p="Assets/Animations/Soldiers/SwiftReview.fbx";
 AssetDatabase.ImportAsset(p);
 var m=(ModelImporter)AssetImporter.GetAtPath(p);
 m.animationType=ModelImporterAnimationType.Human;
 m.avatarSetup=ModelImporterAvatarSetup.CreateFromThisModel;
 m.SaveAndReimport();
 var clip=AssetDatabase.LoadAllAssetsAtPath(p).OfType<AnimationClip>().First(c=>!c.name.StartsWith("__"));
 var g=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Characters/Companions/TacticalSoldier/TacticalSoldier_Rigged.fbx"));
 var mesh=new Mesh();
 try{
 var skin=g.GetComponentInChildren<SkinnedMeshRenderer>();
 string result=clip.humanMotion+" "+clip.length;
 for(int i=0;i<=10;i++){
 clip.SampleAnimation(g,i*clip.length/10);
 skin.BakeMesh(mesh);
 result+=" "+g.GetComponent<Animator>().GetBoneTransform(HumanBodyBones.LeftFoot).position.ToString("F2")+mesh.bounds.size.ToString("F2");
 }
 return result;
 }finally{Object.DestroyImmediate(g);Object.DestroyImmediate(mesh);}
 }
}
