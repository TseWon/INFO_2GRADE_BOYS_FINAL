using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using System.IO;
using System.Linq;
public class TwoSeatBuild{
public static string Main(){
 if(EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorUtility.scriptCompilationFailed || UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty) return "busy or dirty";
 if(EditorSceneManager.playModeStartScene!=null)return "override="+EditorSceneManager.playModeStartScene.name;
 Directory.CreateDirectory("Builds/TwoSeatCheck");
 if(File.Exists("artifacts/TwoSeatBuild.txt"))return "already running";{
 string log="artifacts/TwoSeatBuild.txt";
 File.WriteAllText(log,"started");
 try{
 var scenes=EditorBuildSettings.scenes.Where(s=>s.enabled).Select(s=>s.path).OrderBy(s=>s.EndsWith("/MultiScene1.unity")?0:1).ToArray();
 var r=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=scenes,locationPathName="Builds/TwoSeatCheck/TwoSeatCheck.exe",target=BuildTarget.StandaloneWindows64,options=BuildOptions.Development|BuildOptions.CompressWithLz4});
 File.WriteAllText(log,r.summary.result+" errors="+r.summary.totalErrors+" "+string.Join(",",scenes));
 }catch(System.Exception e){File.WriteAllText(log,e.ToString());}
 };
 return File.ReadAllText("artifacts/TwoSeatBuild.txt");
}}

