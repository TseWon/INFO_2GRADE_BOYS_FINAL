using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
public class StartDirect{
public static string Run(){
for(int i=0;i<SceneManager.sceneCount;i++)if(SceneManager.GetSceneAt(i).isDirty)return "dirty";
EditorSceneManager.OpenScene("Assets/DirectRigQA/DirectQA.unity");
EditorApplication.EnterPlaymode();return "starting";
}}
