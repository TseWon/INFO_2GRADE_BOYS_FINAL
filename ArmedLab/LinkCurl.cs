using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
public class LinkCurl{
public static string Run(){
var q=Object.FindAnyObjectByType<CarryStage>();
if(Application.isPlaying||!q)return "blocked";
var so=new SerializedObject(q);var g=so.FindProperty("gloves");if(g==null)return "reload";
g.objectReferenceValue=AssetDatabase.LoadAssetAtPath<Mesh>("Assets/CarryQA/Curl.asset");
so.ApplyModifiedProperties();EditorSceneManager.SaveScene(q.gameObject.scene);EditorApplication.EnterPlaymode();return "start";}}

