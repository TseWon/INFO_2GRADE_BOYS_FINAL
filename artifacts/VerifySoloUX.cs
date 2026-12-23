using UnityEngine;
using HollowCreek;
using UnityEditor.SceneManagement;
using System.Reflection;
public class VerifySoloUX{
 public static string Main(){
 var scene=EditorSceneManager.NewPreviewScene();
 var r=HollowCreekSession.Rules;
 var stage=r.stage;
 try{
 var go=new GameObject("Preview");
 UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go,scene);
 var c=go.AddComponent<HollowCreekCampaign>();
 c.player=go.AddComponent<SnowFirstPerson>();
 c.player.viewCamera=go.AddComponent<Camera>();
 var flags=BindingFlags.NonPublic|BindingFlags.Instance;
 var type=c.GetType();
 type.GetField("escape",flags).SetValue(c,go.transform);
 type.GetField("finalRun",flags).SetValue(c,true);
 var phase=type.GetField("cooling",flags);
 phase.SetValue(c,System.Enum.Parse(phase.FieldType,"Hide"));
 r.stage=HollowCreek.Stage.Chase;
 foreach(var side in new[]{-1,1}){
 go.transform.position=new Vector3(-76,0,-262);
 object[] args={side,null};
 var check=type.GetMethod("ShelterDestination",flags);
 if(!(bool)check.Invoke(c,args))return "missing sign";
 go.transform.position=(Vector3)args[1];
 if((bool)check.Invoke(c,args))return "sign outside bay";
 }
 foreach(var interaction in new[]{Interaction.Note1,Interaction.Note2,Interaction.Note3,Interaction.Note4,Interaction.Digits,Interaction.Radio,Interaction.Acrostic}){
 var target=go.AddComponent<HollowCreekTarget>();target.campaign=c;
 c.sceneNumber=interaction==Interaction.Acrostic?2:3;
 target.interaction=interaction;
 target.GetType().GetMethod("Start",flags).Invoke(target,null);
 if(target.GetType().GetField("halo",flags).GetValue(target)==null)return "no glow "+interaction;
 }
 return "PASS both shelter destinations and 7 glow targets; menu="+SoloSceneRoutes.BuildIndex("Menu");
 }finally{r.stage=stage;EditorSceneManager.ClosePreviewScene(scene);}
 }}

