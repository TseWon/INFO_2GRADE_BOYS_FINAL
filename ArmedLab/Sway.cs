using UnityEngine;
using UnityEditor;
public class Sway{
public static string Run(){
if(!Application.isPlaying){EditorApplication.delayCall+=()=>EditorApplication.isPlaying=true;return "pending "+EditorApplication.isPlayingOrWillChangePlaymode+" "+EditorApplication.isCompiling;}
var q=Object.FindAnyObjectByType<CarryStage>();q.Select(3);var a=q.actor;a.speed=1;
var c=a.GetBoneTransform(HumanBodyBones.Chest);var l=a.GetBoneTransform(HumanBodyBones.LeftHand);var r=a.GetBoneTransform(HumanBodyBones.RightHand);
var b=new Bounds();float angle=0,y=-10;
for(int i=0;i<64;i++){a.Update(1f/30);q.Follow();if(i==32)b=new Bounds(c.position,Vector3.zero);if(i>=32){b.Encapsulate(c.position);angle=Mathf.Max(angle,Vector3.Angle(r.up,r.position-r.parent.position));y=Mathf.Max(y,l.position.y-q.Contact(true).y);}}
return b.size.ToString("F4")+" angle "+angle+" y "+y+" left "+l.position+" right "+r.position;}}

