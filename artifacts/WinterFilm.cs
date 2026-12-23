using UnityEngine;using UnityEditor;using System.IO;using HollowCreek;using Unity.Collections;
public class WinterFilm{public static string Main(){
if(File.Exists("artifacts/WinterFilm/log.txt")||Time.captureFramerate==24)return "active";
var c=Object.FindAnyObjectByType<HollowCreekCampaign>();
if(!Application.isPlaying||!c||c.sceneNumber!=1||c.Busy)return "busy";
var p=c.player;var cam=p.viewCamera;
EditorApplication.isPaused=false;Time.timeScale=1;Time.captureFramerate=24;
p.Teleport(new Vector3(0,.08f,-76),Quaternion.Euler(0,-24,0));
c.StartCoroutine(Film());return "recording";
System.Collections.IEnumerator Film(){
string folder="artifacts/WinterFilm/";Directory.CreateDirectory(folder);
void Log(string msg)=>File.AppendAllText(folder+"log.txt",msg+"\n");
var rt=RenderTexture.GetTemporary(1280,720,24);var tex=new Texture2D(1280,720,TextureFormat.RGB24,false);
int count=0;bool recording=false;FileStream outFile=null;
void StopFilm(){if(recording){AudioRenderer.Stop();outFile.Dispose();recording=false;Log("end "+count);}}
void Frame(){

if(!recording){recording=AudioRenderer.Start();outFile=File.Create(folder+"mix.f32");Log("record "+recording+" "+AudioSettings.outputSampleRate+" "+AudioSettings.speakerMode);}
int n=AudioRenderer.GetSampleCountForCaptureFrame()*2;
if(n>0){using(var samples=new NativeArray<float>(n,Allocator.Temp)){
AudioRenderer.Render(samples);var bytes=new byte[n*4];System.Buffer.BlockCopy(samples.ToArray(),0,bytes,0,bytes.Length);outFile.Write(bytes,0,bytes.Length);}}
var old=RenderTexture.active;var before=cam.targetTexture;cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,1280,720),0,0,false);RenderTexture.active=old;cam.targetTexture=before;
File.WriteAllBytes(folder+count.ToString("D4")+".jpg",tex.EncodeToJPG(93));count++;
}

try{
var motor=p.GetComponent<CharacterController>();
for(int i=0;i<420;i++){
yield return new WaitForEndOfFrame();
if(i==201||i==212)foreach(var ps in Object.FindObjectsByType<ParticleSystem>())if(ps.name.Contains("condensation")||ps.name.Contains("Hand impact"))Log(ps.name+" "+ps.particleCount);if(i==305)Log("snow="+GameObject.Find("Roof | snow kicked from eaves")?.GetComponent<ParticleSystem>().particleCount);if(i==116)Log("furrows="+Object.FindObjectsByType<LineRenderer>().Length);if(i==52)Log("extraEye="+(GameObject.Find("Socket iris")!=null));if(i==334)Log("shards="+Object.FindObjectsByType<Rigidbody>().Length+" mesh="+System.Linq.Enumerable.First(Object.FindObjectsByType<MeshFilter>(),x=>x.name.Contains("Hexagonal glass dome panels")).sharedMesh.name);if(i%12==0) Log(i+" busy="+c.Busy+" p="+p.transform.position+" m="+c.monster.position+" cam="+cam.transform.eulerAngles);
if((i<235 || i>=290 && i<=335) && i%10==0){
var w=c.monster.GetComponentInChildren<MarrowVisual>();
string msg=i+" ";
foreach(var f in new[]{"claw","flower","legA","legB","head"}){
var tr=(Transform)typeof(MarrowVisual).GetField(f,System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).GetValue(w);msg+=f+tr.position+" ";}
Log(msg);}
Frame();
yield return null;
if(!c.Busy && i<70){
p.transform.rotation=Quaternion.Euler(0,Mathf.SmoothStep(-24,0,Mathf.InverseLerp(10,55,i)),0);
motor.Move(Vector3.forward*.157f);
}
}
}finally{StopFilm();Time.captureFramerate=0;RenderTexture.ReleaseTemporary(rt);Object.Destroy(tex);EditorApplication.isPaused=true;}
}}}









