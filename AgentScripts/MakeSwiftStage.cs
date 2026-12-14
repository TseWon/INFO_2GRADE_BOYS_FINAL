using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using System.Linq;
public static class MakeSwiftStage{
 public static string Run(){
 const string dir="Assets/SwiftQA/";
 var sc=EditorSceneManager.OpenPreviewScene("Assets/Scene/SoloScene1.unity");
 Animator source=sc.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Animator>(true)).First(a=>a.isHuman && a.GetComponentsInParent<Transform>(true).Any(t=>t.name.StartsWith("Miller")));
 var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
 UnityEngine.SceneManagement.SceneManager.SetActiveScene(scene);
 var a=Object.Instantiate(source);
 a.transform.localScale=source.transform.lossyScale;
 a.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
 EditorSceneManager.ClosePreviewScene(sc);
 foreach(var x in a.GetComponentsInChildren<MonoBehaviour>(true))if(x)x.enabled=false;
 a.gameObject.SetActive(true);
 a.enabled=true;
 a.applyRootMotion=false;
 a.cullingMode=AnimatorCullingMode.AlwaysAnimate;
 var c=AnimatorController.CreateAnimatorControllerAtPath(AssetDatabase.GenerateUniqueAssetPath(dir+"Review.controller"));
 var l=c.layers;l[0].iKPass=true;c.layers=l;
 string log=a.name+" "+a.avatar.isValid+" "+a.GetComponentsInChildren<SkinnedMeshRenderer>().Length;
 foreach(string n in SwiftStage.Names){
 string p=dir+"Clips/"+(n=="Walk"?"WalkCycle":n)+".fbx";
 var m=(ModelImporter)AssetImporter.GetAtPath(p);
 m.animationType=ModelImporterAnimationType.Human;m.avatarSetup=ModelImporterAvatarSetup.CreateFromThisModel;
 var clips=m.defaultClipAnimations;
 foreach(var t in clips){t.name=n;t.loopTime=true;t.lockRootRotation=t.lockRootPositionXZ=t.lockRootHeightY=true;}
 m.clipAnimations=clips;m.SaveAndReimport();
 var clip=AssetDatabase.LoadAllAssetsAtPath(p).OfType<AnimationClip>().First(x=>!x.name.StartsWith("__"));
 c.layers[0].stateMachine.AddState(n).motion=clip;
 log+="\n"+n+" "+clip.humanMotion+" "+clip.isLooping+" "+clip.length+" "+clip.frameRate+" "+clip.events.Length;
 }
 a.runtimeAnimatorController=c;
 var q=a.gameObject.AddComponent<SwiftStage>();q.actor=a;
 q.board=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Characters/ResearchClipboard.prefab"),a.transform).transform;
 q.board.gameObject.SetActive(false);
 q.lens=new GameObject("Orbit").AddComponent<Camera>();q.lens.orthographic=true;q.lens.transform.position=new Vector3(0,1,4);q.lens.transform.rotation=Quaternion.Euler(0,180,0);
 q.lens.clearFlags=CameraClearFlags.SolidColor;q.lens.backgroundColor=new Color(.16f,.2f,.25f);
 foreach(int yaw in new[]{155,-35}){var light=new GameObject("Studio").AddComponent<Light>();light.type=LightType.Directional;light.intensity=yaw>0?1.2f:.8f;light.transform.rotation=Quaternion.Euler(38,yaw,0);}
 q.grid=new GameObject("Grid").transform;
 var mat=new Material(Shader.Find("Standard"));mat.color=Color.gray;
 AssetDatabase.CreateAsset(mat,AssetDatabase.GenerateUniqueAssetPath(dir+"Floor.mat"));
 for(int i=-5;i<=5;i++)for(int j=-5;j<=5;j++){
 var tile=GameObject.CreatePrimitive(PrimitiveType.Cube);tile.transform.parent=q.grid;tile.transform.position=new Vector3(i,-.05f,j);tile.transform.localScale=new Vector3(.99f,.1f,.99f);tile.GetComponent<Renderer>().sharedMaterial=mat;
 }
 AssetDatabase.SaveAssets();
 EditorSceneManager.SaveScene(scene,dir+"SoldierQA.unity");
 return log;
 }
}
