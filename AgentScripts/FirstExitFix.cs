using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Linq;
public class FirstExitFix{
public static string Run(){
var s=UnityEngine.SceneManagement.SceneManager.GetSceneByName("MultiScene1");
if(EditorApplication.isPlayingOrWillChangePlaymode||!s.isLoaded)return "not ready";
var sign=s.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).Single(a=>a.name=="ExitSign"&&a.parent.name=="06_Exit").GetComponent<TextMesh>();
var door=sign.transform.parent.Find("ExitDoor_ReplaceVisual");
if(sign.text!="EXIT"||Mathf.Abs(Mathf.DeltaAngle(door.eulerAngles.y,0))>.1f)return "unexpected";
if(!EditorSceneManager.SaveScene(s,"tmp/BeforeExit_"+System.DateTime.Now.ToString("yyyyMMddHHmmss")+".unity",true))return "backup failed";
var bounds=door.GetComponent<Renderer>().bounds;
Undo.RecordObjects(new Object[]{sign,door},"First room exit");
sign.text="";
door.Rotate(0,180,0,Space.Self);
EditorSceneManager.MarkSceneDirty(s);
return "saved="+EditorSceneManager.SaveScene(s)+" text length="+sign.text.Length+" rotation="+door.eulerAngles+" before="+bounds+" after="+door.GetComponent<Renderer>().bounds;
}}
