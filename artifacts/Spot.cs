using UnityEngine;using UnityEditor;using System.IO;using HollowCreek;using Unity.Collections;public static class Spot {public static string Main(){if(typeof(MarrowVisual).GetMethod("PrepareContacts",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance)==null || Resources.Load<AudioClip>("D9/DuctClaw")==null)return "not yet compiled";if(typeof(HollowCreekCampaign).GetProperty("ExitReach")==null)return "old";var first=Object.FindAnyObjectByType<HollowCreekCampaign>();if(!Application.isPlaying||!first||first.sceneNumber!=4)return "not in scene";
var flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
var hud=Object.FindAnyObjectByType<HollowCreekHud>();hud.GetType().GetField("canClose",flags).SetValue(hud,true);hud.Close();
first.GetType().GetField("deathShown",flags).SetValue(first,false);
first.GetType().GetMethod("StartEscape",flags).Invoke(first,new object[]{true});
Time.captureFramerate=24;Time.timeScale=1;EditorApplication.isPaused=false;first.StartCoroutine(Check());return "checking";
System.Collections.IEnumerator Check(){
var p=first.player;var cam=p.viewCamera;var o=new Vector3(-140,0,-120);
var t=first.GetType();
p.enabled=false;
for(int i=0;i<3;i++){
 p.Teleport(o+new Vector3(i==0?22.5f:25.15f,.05f,0),Quaternion.Euler(0,i==1?79:90,0));
 cam.transform.localRotation=Quaternion.identity;
 if(i==2){var trip=t.GetMethod("NearbyTrip",flags).Invoke(first,null);if(trip!=null)t.GetMethod("PullTrip",flags).Invoke(first,new object[]{trip});}
 for(int j=0;j<(i==0?8:i==1?10:16);j++)yield return null;
 var rt=RenderTexture.GetTemporary(800,450,24);var old=RenderTexture.active;var before=cam.targetTexture;cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;var tex=new Texture2D(800,450,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,800,450),0,0,false);RenderTexture.active=old;cam.targetTexture=before;
 File.WriteAllBytes("artifacts/Spot"+i+".jpg",tex.EncodeToJPG(93));RenderTexture.ReleaseTemporary(rt);Object.Destroy(tex);
 }
Time.captureFramerate=0;p.enabled=true;EditorApplication.isPaused=true;
}}}