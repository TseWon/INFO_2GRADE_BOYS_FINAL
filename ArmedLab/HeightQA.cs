using UnityEditor;
using UnityEngine;
public class HeightQA{
public static string Run(){
var q=Object.FindAnyObjectByType<ArmedStage>();
var a=q.actor;
var hip=a.GetBoneTransform(HumanBodyBones.Hips);
for(int i=0;i<2;i++){
float[] y=new float[61];
for(int k=0;k<2;k++){
q.Select(i+k*2);
for(int j=0;j<=60;j++){
a.Play(ArmedStage.Names[i+k*2],0,j/60f);a.Update(0);
y[j]+=(k==0?1:-1)*hip.position.y;}}
var path="Assets/ArmedQA/Armed"+ArmedStage.Names[i]+".anim";
var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
var b=EditorCurveBinding.FloatCurve("",typeof(Animator),"RootT.y");
var f=AnimationUtility.GetEditorCurve(clip,b);
var g=new AnimationCurve();
for(int j=0;j<=60;j++){float t=clip.length*j/60;g.AddKey(t,f.Evaluate(t)+y[j]/a.humanScale);}
for(int j=1;j<60;j++)g.SmoothTangents(j,0);
AnimationUtility.SetEditorCurve(clip,b,g);EditorUtility.SetDirty(clip);AssetDatabase.SaveAssetIfDirty(clip);}
a.Rebind();q.Select(2);return "adjusted";}}
