using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using System.IO;
using System.Linq;
public class BoothBuild{
public static string Main(){
 if(EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling||EditorUtility.scriptCompilationFailed||UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty||EditorSceneManager.playModeStartScene!=null)return "busy or errors";
 string log="artifacts/BoothBuild.txt";
 AssetDatabase.ImportAsset("Assets/Scripts(Multi)/Resources/ClearMonitorPage.txt",ImportAssetOptions.ForceSynchronousImport);
 if(!Resources.Load<TextAsset>("ClearMonitorPage")||typeof(FacilityEscape.ClearMonitor).GetMethod("Publish",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance)==null)return "old";
 foreach(var name in new[]{"HollowCreek","MultiEscape"}){
 if(File.Exists(log)&&File.ReadAllText(log).Contains(name+" started"))continue;
 string dir="Builds/"+name; Directory.CreateDirectory(dir);
 File.AppendAllText(log,name+" started\n");
 try{
 var scenes=EditorBuildSettings.scenes.Where(s=>s.enabled&&(name=="HollowCreek"||s.path.EndsWith("/MultiScene1.unity"))).Select(s=>s.path).ToArray();
 File.AppendAllText(log,string.Join(",",scenes)+"\n");
 var r=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=scenes,locationPathName=dir+"/"+name+".exe",target=BuildTarget.StandaloneWindows64,options=BuildOptions.CompressWithLz4});
 File.AppendAllText(log,name+" "+r.summary.result+" errors="+r.summary.totalErrors+"\n");
 }catch(System.Exception e){File.AppendAllText(log,e.ToString());break;}
 }
 return File.ReadAllText(log);}}
