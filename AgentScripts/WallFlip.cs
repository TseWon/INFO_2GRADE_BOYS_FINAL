using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Linq;
public class WallFlip{
public static string Run(){
var s=UnityEngine.SceneManagement.SceneManager.GetSceneByName("MultiScene1");
if(EditorApplication.isPlayingOrWillChangePlaymode||!s.isLoaded)return "not ready";
var all=s.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).ToArray();
var left=all.Single(t=>t.name=="FrontLeft"&&t.parent.name=="01_Room_ReplaceVisuals");
var right=left.parent.Find("FrontRight");
var door=all.Single(t=>t.name=="ExitDoor_ReplaceVisual"&&t.parent.name=="06_Exit");
if(!right||!EditorSceneManager.SaveScene(s,"tmp/BeforeWall_"+System.DateTime.Now.ToString("yyyyMMddHHmmss")+".unity",true))return "backup failed";
Undo.RecordObjects(new Object[]{left,right,door},"Correct observer room wall panels");
door.rotation=Quaternion.identity;
left.rotation=right.rotation=Quaternion.Euler(0,0,180);
foreach(var t in new[]{left,right,door})PrefabUtility.RecordPrefabInstancePropertyModifications(t);
EditorSceneManager.MarkSceneDirty(s);
return "saved "+EditorSceneManager.SaveScene(s)+" door "+door.eulerAngles+" walls "+left.eulerAngles+right.eulerAngles+" sign length "+all.Single(t=>t.name=="ExitSign").GetComponent<TextMesh>().text.Length;
}}
