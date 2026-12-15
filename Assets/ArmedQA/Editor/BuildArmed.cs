using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using System.Linq;
public static class BuildArmed {
 const string d="Assets/ArmedQA/";
 [MenuItem("Tools/Armed QA/Build")]
 public static void Build(){Debug.Log(Run());}
 public static string Run(){
 if(EditorApplication.isPlaying||System.IO.File.Exists(d+"ArmedQA.unity"))return "Stop play or open existing QA";
 var gun=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Blender/ProjectNullMonsterRig/Gun1.blend");
 if(!gun||!gun.GetComponentInChildren<MeshRenderer>(true))return "Gun1 import missing";
 var imp=(ModelImporter)AssetImporter.GetAtPath(d+"Source.fbx");
 imp.animationType=ModelImporterAnimationType.Human;imp.avatarSetup=ModelImporterAvatarSetup.CreateFromThisModel;imp.SaveAndReimport();
 var src=AssetDatabase.LoadAllAssetsAtPath(d+"Source.fbx").OfType<AnimationClip>().First(x=>!x.name.StartsWith("__"));
 if(!src.humanMotion)return "Source not human";
 var arms=AnimationUtility.GetCurveBindings(src).Where(b=>b.type==typeof(Animator)&&new[]{"Shoulder","Arm","Hand"}.Any(k=>b.propertyName.Contains(k))).ToArray();
 if(arms.Length<8)return "Arm tracks missing";
 if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return "Cancelled";
 if(!AssetDatabase.CopyAsset("Assets/DirectRigQA/DirectQA.unity",d+"ArmedQA.unity"))return "copy failed";
 var scene=EditorSceneManager.OpenScene(d+"ArmedQA.unity");
 var old=Object.FindAnyObjectByType<DirectStage>();
 var q=old.gameObject.AddComponent<ArmedStage>();q.actor=old.actor;q.lens=old.lens;q.grid=old.grid;q.walk=old.walk;
 Object.DestroyImmediate(old);
 var ctrl=AnimatorController.CreateAnimatorControllerAtPath(d+"Armed.controller");
 var sm=ctrl.layers[0].stateMachine;
 var baseClips=q.actor.runtimeAnimatorController.animationClips;
 for(int i=0;i<4;i++){
 var n=ArmedStage.Names[i];
 var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/DirectRigQA/"+ArmedStage.Names[i%2]+"Stable.anim");
 if(i>=2){
 clip=Object.Instantiate(clip);clip.name=n;
 foreach(var b in arms){
 var f=AnimationUtility.GetEditorCurve(src,b);
 float avg=Enumerable.Range(0,60).Average(k=>f.Evaluate(k*src.length/60f));
 var g=new AnimationCurve();
 for(int j=0;j<=60;j++){
 float v=avg;
 for(int k=-3;k<=3;k++)v+=(f.Evaluate(((j+k+60)%60)*src.length/60f)-avg)*(i==2?.04f:.18f)/7;
 g.AddKey(j*clip.length/60f,v);}
 for(int j=1;j<60;j++)g.SmoothTangents(j,0);
 AnimationUtility.SetEditorCurve(clip,b,g);
 }
 AssetDatabase.CreateAsset(clip,d+n.Replace(" ","")+".anim");
 }
 sm.AddState(n,new Vector3(300,i*70,0)).motion=clip;
 }
 q.actor.runtimeAnimatorController=ctrl;
 q.prop=new GameObject("Gun1 Visual").transform;
 var model=Object.Instantiate(gun,q.prop);model.transform.localPosition=Vector3.zero;
 var renderer=model.GetComponentInChildren<MeshRenderer>(true);
 float w=renderer.bounds.size.x;
 if(w>0){model.transform.localScale*=.84f/w;model.transform.position-=renderer.bounds.center;}
 q.prop.gameObject.SetActive(false);
 EditorUtility.SetDirty(q.actor);AssetDatabase.SaveAssets();EditorSceneManager.SaveScene(scene);
 return "Built "+arms.Length+" arm curves, human "+q.actor.isHuman;
 }}

