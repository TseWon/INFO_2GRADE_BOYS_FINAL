using UnityEngine;using UnityEditor;using UnityEditor.SceneManagement;
public class TestMulti{public static string Main(){
if(EditorUtility.scriptCompilationFailed||EditorApplication.isPlayingOrWillChangePlaymode)return "busy";
var current=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
if(current.isDirty||EditorSceneManager.sceneCount!=1)return "unsaved";
EditorSceneManager.playModeStartScene=null;
var next=EditorSceneManager.OpenScene("Assets/Scene/MultiScene1.unity");
EditorApplication.isPlaying=true;return next.name;}}