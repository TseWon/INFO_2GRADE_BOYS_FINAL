using UnityEngine;using UnityEditor.SceneManagement;using HollowCreek;using System.IO;using System.Linq;
public class Survey{public static string Main(){
if(Application.isPlaying||UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty)return "busy";
var s=EditorSceneManager.OpenScene("Assets/Scene/SoloScene1.unity");
var c=Object.FindAnyObjectByType<HollowCreekCampaign>();string t="start "+c.start.position+" monster "+c.monster.name+" "+c.monster.localScale+"\n";
foreach(var a in Object.FindObjectsByType<HollowCreekTarget>())t+=a.interaction+" "+a.transform.position+"\n";
foreach(var r in s.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<Renderer>(true))){
var b=r.bounds;if(r.transform.IsChildOf(c.monster)||(b.center.z>-65&&b.size.magnitude>3&&b.center.z<0&&Mathf.Abs(b.center.x)<23))t+=r.name+" "+b.center+" "+b.size+"\n";}
File.WriteAllText("artifacts/survey.txt",t);return t.Substring(0,Mathf.Min(t.Length,440));}}
