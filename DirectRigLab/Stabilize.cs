using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using System.Linq;
public class Stabilize{
public static string Run(){
const string d="Assets/DirectRigQA/";
var q=Object.FindAnyObjectByType<DirectStage>();
if(!q||q.gameObject.scene.path!=d+"DirectQA.unity"||EditorApplication.isPlaying||q.gameObject.scene.isDirty)return "check scene";
var original=AssetDatabase.LoadAssetAtPath<AnimatorController>(d+"Review.controller");
var ctrl=AnimatorController.CreateAnimatorControllerAtPath(AssetDatabase.GenerateUniqueAssetPath(d+"Stable.controller"));
string log="";
foreach(var n in new[]{"Idle","Walk"}){
var src=original.animationClips.First(x=>x.name==n);
var c=Object.Instantiate(src);c.name=n;
bool idle=n=="Idle";
int count=Mathf.RoundToInt(c.length*c.frameRate);
foreach(var b in AnimationUtility.GetCurveBindings(src)){
string p=b.propertyName;
if(!(p.Contains(" Leg ")||p.Contains(" Foot ")||p.Contains(" Toes ")||p.StartsWith("LeftFoot")||p.StartsWith("RightFoot")||p.StartsWith("Root")))continue;
var f=AnimationUtility.GetEditorCurve(src,b);
float dt=c.length/count;
float mean=Enumerable.Range(0,count).Average(i=>f.Evaluate(i*dt));
float[] v=new float[count];
for(int i=0;i<count;i++){
float sum=0;
int[] weights={1,6,15,20,15,6,1};
for(int j=-3;j<=3;j++)sum+=weights[j+3]*f.Evaluate(((i+j+count)%count)*dt)/64;
v[i]=idle?Mathf.Lerp(mean,sum,.08f):sum;
}
var g=new AnimationCurve();
for(int i=0;i<=count;i++){
float slope=(v[(i+1)%count]-v[(i+count-1)%count])/(2*dt);
g.AddKey(new Keyframe(i*dt,v[i%count],slope,slope));}
AnimationUtility.SetEditorCurve(c,b,g);
}
AssetDatabase.CreateAsset(c,AssetDatabase.GenerateUniqueAssetPath(d+n+"Stable.anim"));
ctrl.layers[0].stateMachine.AddState(n).motion=c;
log+=n+" "+c.length+" "+c.isLooping+" ";
}
q.actor.runtimeAnimatorController=ctrl;EditorUtility.SetDirty(q.actor);
AssetDatabase.SaveAssets();EditorSceneManager.SaveScene(q.gameObject.scene);
EditorApplication.EnterPlaymode();return log;
}}
