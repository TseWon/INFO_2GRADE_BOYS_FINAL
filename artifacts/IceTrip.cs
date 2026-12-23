using UnityEngine;using UnityEditor;using System.IO;using HollowCreek;using Unity.Collections;public static class IceTrip {public static string Main(){var initc=Object.FindAnyObjectByType<HollowCreekCampaign>();if(!Application.isPlaying||initc==null||initc.sceneNumber!=3)return "not in scene";
var initf=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;var inittype=initc.GetType();var inito=new Vector3(-140,0,-120);var initp=initc.player;var initcam=initp.viewCamera;var initm=initc.monster;
EditorApplication.isPaused=false;Time.timeScale=1;
var hud=Object.FindAnyObjectByType<HollowCreekHud>();hud.GetType().GetField("canClose",initf).SetValue(hud,true);hud.Close();
if((Transform)inittype.GetField("escape",initf).GetValue(initc))inittype.GetMethod("Retry",initf).Invoke(initc,null);else inittype.GetMethod("StartEscape",initf).Invoke(initc,new object[]{false});
foreach(string key in new[]{"falling","burst","sealedRoom","inPumps","finalRun","gatePassed","gateBroken"})inittype.GetField(key,initf).SetValue(initc,true);
inittype.GetField("gateClock",initf).SetValue(initc,10f);
initp.Teleport(inito+new Vector3(64,.04f,-130),Quaternion.Euler(0,180,0));initm.position=inito+new Vector3(64,0,-120);
var trail=(System.Collections.Generic.Queue<Vector3>)inittype.GetField("trail",initf).GetValue(initc);trail.Clear();trail.Enqueue(initp.transform.position);inittype.GetField("lastTrail",initf).SetValue(initc,initp.transform.position);
var first=Object.FindAnyObjectByType<HollowCreekCampaign>();
if(!Application.isPlaying||!first||first.sceneNumber!=3)return "wrong scene";
var o=new Vector3(-140,0,-120);string log="artifacts/IceTrip.txt";File.WriteAllText(log,"");
var prev=Time.captureDeltaTime;float elapsed=0;
void Log(string msg)=>File.AppendAllText(log,elapsed.ToString("F2")+" "+msg+"\n");
void OnVent(){
 if(!Application.isPlaying){EditorApplication.update-=OnVent;return;}
 var next=Object.FindAnyObjectByType<HollowCreekCampaign>();
 if(!next||next.sceneNumber!=4||!next.player||next.Rules==null||next.Rules.stage!=Stage.Vent)return;
 EditorApplication.update-=OnVent;next.StartCoroutine(Run(next,true));
}
EditorApplication.isPaused=false;Time.captureFramerate=15;first.StartCoroutine(Hide());System.Collections.IEnumerator Hide(){var dest=new[]{new Vector3(64,0,-152),new Vector3(59,0,-152),new Vector3(59,0,-149)};
int leg=0;int wait=0;initp.enabled=false;for(int i=0;i<295;i++){if(leg<3){var d=dest[leg]+o-initp.transform.position;d.y=0;if(d.magnitude<.18f)leg++;else{initp.transform.rotation=Quaternion.LookRotation(d);initp.Move(Vector2.up,true,1f/15);}}yield return null;}first.StartCoroutine(Run(first,false));};return "running";
System.Collections.IEnumerator Run(HollowCreekCampaign c,bool vent){
 var p=c.player;var cam=p.viewCamera;var f=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
 var late=p.GetType().GetMethod("LateUpdate",f);var t=c.GetType();
 Vector3 D(float x,float z)=>new Vector3(x,0,-z);
 var goals=vent?new[]{D(20,0),D(26,0),D(26,12),D(10,12),D(10,36),D(54,36),D(54,50),D(56.75f,50)}:
 new[]{D(59,152),D(64,152),D(64,176),D(97.8f,176),D(96,180),D(96,196),D(78,195),D(70,195),D(61,197),D(53,197),D(53,200),D(49,200),D(49,196),D(16,196),D(15,178),D(15,169),D(16,152),D(28,153),D(36,153),D(48,152),D(48,136),D(56,136),D(56,120),D(51,120),D(51,124),D(51.96f,124)};
 p.enabled=false;Log("start "+c.Rules.stage+" "+(p.transform.position-o));
 string folder="artifacts/"+(vent?"IceVent":"IcePipe")+"/";Directory.CreateDirectory(folder);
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
bool transfer=false;
 try{
 for(int i=0;i<goals.Length;i++){
 float start=elapsed;Time.captureFramerate=24;
 while(true){
 var d=goals[i]+o-p.transform.position;d.y=0;
 if(d.magnitude<.19f)break;
 if(elapsed-start>14||c.Rules.stage==Stage.Dead){Log("STOP "+i+" "+(p.transform.position-o)+" "+c.Rules.stage);yield break;}
 p.transform.rotation=Quaternion.RotateTowards(p.transform.rotation,Quaternion.LookRotation(d),10);
 cam.transform.localRotation=Quaternion.identity;
 p.Move(new Vector2(Vector3.Dot(d.normalized,p.transform.right),Vector3.Dot(d.normalized,p.transform.forward)),true,Mathf.Min(1f/24,d.magnitude/4.65f));late.Invoke(p,null);
 elapsed+=1f/24;yield return null;var local=p.transform.position-o;if(vent?local.x>28&&local.z<-34:local.x<79&&local.x>40&&local.z<-190)Frame();else StopFilm();
 }
 Log(i+" "+(p.transform.position-o)+" gap "+c.PursuerDistance.ToString("F1")+" "+c.Rules.stage);
 if(!vent&&i==3){t.GetMethod("PowerRelay",f).Invoke(c,null);Log("relay "+t.GetField("cooling",f).GetValue(c));}

 }
 foreach(var a in Object.FindObjectsByType<HollowCreekTarget>(FindObjectsSortMode.None)){
 if(a.interaction!=(vent?Interaction.Exit:Interaction.Vent)||!a.Available||Vector3.Distance(a.transform.position,cam.transform.position)>2.7f)continue;
 Log("use "+a.label);
 if(!vent){transfer=true;EditorApplication.update+=OnVent;}
 a.Use();Log("stage "+c.Rules.stage);
 if(vent){for(int j=0;j<180;j++){elapsed+=1f/24;yield return null;Frame();if(!c.Busy)break;}Log("finished "+c.Rules.stage+" monster="+c.monster.gameObject.activeSelf);}
 yield break;
 }
 Log("no target");
 }finally{StopFilm();RenderTexture.ReleaseTemporary(rt);Object.Destroy(tex);if(p)p.enabled=true;if(!transfer){Time.captureDeltaTime=prev;EditorApplication.isPaused=true;}}
}}}
