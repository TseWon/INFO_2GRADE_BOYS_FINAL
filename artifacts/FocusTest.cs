using UnityEngine;using UnityEditor;using System.IO;using HollowCreek;using Unity.Collections;public static class FocusTest {public static string Main(){if(typeof(MarrowVisual).GetMethod("PrepareContacts",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance)==null || Resources.Load<AudioClip>("D9/DuctClaw")==null)return "not yet compiled";if(typeof(HollowCreekCampaign).GetProperty("ExitReach")==null)return "old";var first=Object.FindAnyObjectByType<HollowCreekCampaign>();if(!Application.isPlaying||!first||first.sceneNumber!=4)return "not in scene";
var flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
var hud=Object.FindAnyObjectByType<HollowCreekHud>();hud.GetType().GetField("canClose",flags).SetValue(hud,true);hud.Close();
first.GetType().GetField("deathShown",flags).SetValue(first,false);
first.GetType().GetMethod("StartEscape",flags).Invoke(first,new object[]{true});
Time.captureFramerate=24;Time.timeScale=1;EditorApplication.isPaused=false;first.StartCoroutine(Check());return "checking";
System.Collections.IEnumerator Check(){
var p=first.player;var cam=p.viewCamera;var o=new Vector3(-140,0,-120);
var t=first.GetType();
p.enabled=false;
for(int i=0;i<9;i++){
 p.Teleport(o+new Vector3(40,-3.98f,-36),Quaternion.Euler(0,-90,0));
 cam.transform.localRotation=Quaternion.identity;
 if(false){var trip=t.GetMethod("NearbyTrip",flags).Invoke(first,null);if(trip!=null)t.GetMethod("PullTrip",flags).Invoke(first,new object[]{trip});}
 for(int j=0;j<5;j++){
 var trail=t.GetField("trail",flags).GetValue(first);trail.GetType().GetMethod("Clear").Invoke(trail,null);
 first.monster.position=o+new Vector3(36.9f+j*.13f,-3.98f,-36);
 yield return null;
 }
 var eyes=System.Array.FindAll(first.monster.GetComponentsInChildren<Transform>(),b=>b.name=="Socket iris");
if(eyes.Length==2){
var side=(eyes[1].position-eyes[0].position).normalized;
var unit=Vector3.Distance(eyes[1].position,eyes[0].position)/.142f;
var front=Vector3.Cross(Vector3.up,side).normalized;
eyes[1].position+=unit*(side*.035f+front*.048f+Vector3.up*.01f);
}
var rt=RenderTexture.GetTemporary(800,450,24);var old=RenderTexture.active;var before=cam.targetTexture;cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;var tex=new Texture2D(800,450,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,800,450),0,0,false);RenderTexture.active=old;cam.targetTexture=before;
 File.WriteAllBytes("artifacts/FocusTest"+i+".jpg",tex.EncodeToJPG(93));RenderTexture.ReleaseTemporary(rt);Object.Destroy(tex);
 }
Time.captureFramerate=0;p.enabled=true;EditorApplication.isPaused=true;
}}}