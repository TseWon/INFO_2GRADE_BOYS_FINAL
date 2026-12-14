using UnityEngine;
using UnityEditor;
using System.Linq;
public class Knees{
public static string Run(){
if(EditorApplication.isPlaying){EditorApplication.ExitPlaymode();return "stopping";}
string s="";
foreach(var n in new[]{"Idle","Walk"}){
var c=AssetDatabase.LoadAllAssetsAtPath("Assets/DirectRigQA/"+n+".fbx").OfType<AnimationClip>().First(x=>!x.name.StartsWith("__"));
foreach(var b in AnimationUtility.GetCurveBindings(c).Where(x=>x.propertyName.Contains("Left Leg")||x.propertyName.Contains("Left Lower Leg")||x.propertyName=="RootT.y")){
var f=AnimationUtility.GetEditorCurve(c,b);
s+=n+b.propertyName+" "+string.Join(",",Enumerable.Range(0,31).Select(i=>f.Evaluate(c.length*i/30).ToString("F3")))+"\n";
}}
return s;}}
