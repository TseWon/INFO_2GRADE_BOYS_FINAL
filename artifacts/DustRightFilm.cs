using UnityEngine;using UnityEditor;using HollowCreek;using System.IO;using Unity.Collections;
public static class DustRightFilm {public static string Main(){var c=Object.FindAnyObjectByType<HollowCreekCampaign>();if(!Application.isPlaying||c==null||c.sceneNumber!=3)return "not in scene";
var f=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;var type=c.GetType();var o=new Vector3(-140,0,-120);var p=c.player;var cam=p.viewCamera;var m=c.monster;
EditorApplication.isPaused=false;Time.timeScale=1;
var hud=Object.FindAnyObjectByType<HollowCreekHud>();hud.GetType().GetField("canClose",f).SetValue(hud,true);hud.Close();
if((Transform)type.GetField("escape",f).GetValue(c))type.GetMethod("Retry",f).Invoke(c,null);else type.GetMethod("StartEscape",f).Invoke(c,new object[]{false});
foreach(string key in new[]{"falling","burst","sealedRoom","inPumps","finalRun","gatePassed","gateBroken"})type.GetField(key,f).SetValue(c,true);
type.GetField("gateClock",f).SetValue(c,10f);
p.Teleport(o+new Vector3(64,.04f,-130),Quaternion.Euler(0,180,0));m.position=o+new Vector3(64,0,-120);
var trail=(System.Collections.Generic.Queue<Vector3>)type.GetField("trail",f).GetValue(c);trail.Clear();trail.Enqueue(p.transform.position);type.GetField("lastTrail",f).SetValue(c,p.transform.position);
string folder="artifacts/DustRight/";Directory.CreateDirectory(folder);
File.WriteAllText(folder+"dust.txt",((Transform)type.GetField("escape",f).GetValue(c)).Find("Drifting dust").GetComponent<ParticleSystemRenderer>().sharedMaterial.shader.name);var config=AudioSettings.GetConfiguration();
c.StartCoroutine(Capture());return "start "+config.sampleRate+" "+config.speakerMode;
System.Collections.IEnumerator Capture(){
int fps=30;var prev=Time.captureDeltaTime;var bg=Application.runInBackground;Application.runInBackground=true;
var rt=RenderTexture.GetTemporary(1280,720,24);var tex=new Texture2D(1280,720,TextureFormat.RGB24,false);var before=cam.targetTexture;
var late=p.GetType().GetMethod("LateUpdate",f);var dest=new[]{new Vector3(64,0,-152),new Vector3(69,0,-152),new Vector3(69,0,-149)};
int leg=0;int wait=0;int count=0;int channels=config.speakerMode==AudioSpeakerMode.Stereo?2:1;
File.WriteAllText(folder+"log.txt","begin "+config.sampleRate+" "+channels+"\n");Time.captureFramerate=fps;p.enabled=false;
bool rendering=false;
var security=new GameObject("Review angle").AddComponent<Camera>();
security.CopyFrom(cam);security.enabled=false;security.transform.position=o+new Vector3(64,3.4f,-154.6f);security.transform.LookAt(o+new Vector3(64,1.45f,-147));security.fieldOfView=48;
var small=RenderTexture.GetTemporary(352,198,24);security.targetTexture=small;
try{
using(var outFile=File.Create(folder+"mix.f32")){
for(int i=0;i<660;i++){
if(leg<3){
var d=dest[leg]+o-p.transform.position;d.y=0;
if(d.magnitude<.12f)leg++;
else{p.transform.rotation=Quaternion.RotateTowards(p.transform.rotation,Quaternion.LookRotation(d),8);
p.Move(new Vector2(Vector3.Dot(d.normalized,p.transform.right),Vector3.Dot(d.normalized,p.transform.forward)),true,Mathf.Min(1f/fps,d.magnitude/4.5f));}}
else{
wait++;float yaw=wait<370?-90:Mathf.Lerp(-90,-123,Mathf.SmoothStep(0,1,(wait-370)/50f));
p.transform.rotation=Quaternion.RotateTowards(p.transform.rotation,Quaternion.Euler(0,yaw,0),6);
cam.transform.localRotation=Quaternion.Euler(-5*Mathf.Clamp01(wait/18f),0,0);}
late.Invoke(p,null);
if(i==65){rendering=AudioRenderer.Start();File.AppendAllText(folder+"log.txt","render "+rendering+"\n");}
yield return null;
if(i<65)continue;
int n=AudioRenderer.GetSampleCountForCaptureFrame()*channels;
if(n>0){using(var samples=new NativeArray<float>(n,Allocator.Temp)){
AudioRenderer.Render(samples);var bytes=new byte[n*4];System.Buffer.BlockCopy(samples.ToArray(),0,bytes,0,bytes.Length);outFile.Write(bytes,0,bytes.Length);}}
if(count%30==0)File.AppendAllText(folder+"log.txt",count+" "+n+" "+(p.transform.position-o)+" "+(m.position-o)+" "+c.InspectionWeight+" "+type.GetField("cooling",f).GetValue(c)+"\n");
var old=RenderTexture.active;cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,1280,720),0,0,false);if(i>=180 && (i<246 || i>=420)){security.Render();RenderTexture.active=small;tex.ReadPixels(new Rect(0,0,352,198),912,506,false);}RenderTexture.active=old;cam.targetTexture=before;
File.WriteAllBytes(folder+count.ToString("D4")+".jpg",tex.EncodeToJPG(93));count++;}}
}finally{security.targetTexture=null;Object.Destroy(security.gameObject);RenderTexture.ReleaseTemporary(small);if(rendering)AudioRenderer.Stop();Time.captureDeltaTime=prev;Application.runInBackground=bg;p.enabled=true;cam.targetTexture=before;RenderTexture.ReleaseTemporary(rt);Object.Destroy(tex);File.AppendAllText(folder+"log.txt","end "+count+"\n");}
EditorApplication.isPaused=true;}}}
