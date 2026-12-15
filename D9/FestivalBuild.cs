using UnityEngine;
using UnityEditor;
using System.Linq;
using System.IO;
public class FestivalBuild{
public static string Run(){
if(EditorApplication.isPlaying||BuildPipeline.isBuildingPlayer||EditorApplication.isCompiling)return "busy";
string dir=Path.GetFullPath("D9/WinTest");
if(Directory.Exists(dir))return "existing";
Directory.CreateDirectory(dir);
var paths=Enumerable.Range(1,5).Select(i=>"Assets/Scene/SoloScene"+i+".unity").ToArray();

try{
var report=BuildPipeline.BuildPlayer(paths,dir+"/HollowCreek.exe",BuildTarget.StandaloneWindows64,BuildOptions.None);
File.WriteAllText("D9/report.txt",report.summary.result+" errors "+report.summary.totalErrors+" warnings "+report.summary.totalWarnings+" "+report.summary.totalSize);
}catch(System.Exception e){File.WriteAllText("D9/report.txt",e.ToString());}
return "finished";}}

