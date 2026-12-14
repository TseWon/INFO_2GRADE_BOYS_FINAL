using UnityEditor;
public class Feet{
public static void Run(){
if(EditorApplication.isPlaying){EditorApplication.ExitPlaymode();return;}
foreach(string n in new[]{"Idle","Walk"}){
var m=(ModelImporter)AssetImporter.GetAtPath("Assets/DirectRigQA/"+n+".fbx");
var c=m.clipAnimations;
foreach(var t in c){t.heightFromFeet=true;t.keepOriginalPositionY=false;}
m.clipAnimations=c;m.SaveAndReimport();
}
EditorApplication.EnterPlaymode();
}}
