using UnityEngine;using UnityEditor;using System.IO;using HollowCreek;using Unity.Collections;public static class HingeRun {public static string Main(){if(typeof(MarrowVisual).GetMethod("PrepareContacts",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance)==null || Resources.Load<AudioClip>("D9/DuctClaw")==null)return "not yet compiled";if(typeof(HollowCreekCampaign).GetProperty("ExitReach")==null)return "old";var first=Object.FindAnyObjectByType<HollowCreekCampaign>();if(!Application.isPlaying||!first||first.sceneNumber!=4)return "not in scene";
var flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
var hud=Object.FindAnyObjectByType<HollowCreekHud>();hud.GetType().GetField("canClose",flags).SetValue(hud,true);hud.Close();
first.GetType().GetField("deathShown",flags).SetValue(first,false);
foreach(var key in new[]{"DuctGrab","DuctBite"})first.GetType().GetProperty(key).SetValue(first,0f);
first.GetType().GetMethod("StartEscape",flags).Invoke(first,new object[]{true});
Time.timeScale=1;var o=new Vector3(-140,0,-120);string log="artifacts/HingeRunLog.txt";File.WriteAllText(log,"");
var prev=Time.captureDeltaTime;float elapsed=0;
void Log(string msg)=>File.AppendAllText(log,elapsed.ToString("F2")+" "+msg+"\n");
void OnVent(){
 if(!Application.isPlaying){EditorApplication.update-=OnVent;return;}
 var next=Object.FindAnyObjectByType<HollowCreekCampaign>();
 if(!next||next.sceneNumber!=4||!next.player||next.Rules==null||next.Rules.stage!=Stage.Vent)return;
 EditorApplication.update-=OnVent;next.StartCoroutine(Run(next,true));
}
EditorApplication.isPaused=false;Time.captureFramerate=24;first.StartCoroutine(Run(first,true));return "running";
System.Collections.IEnumerator Run(HollowCreekCampaign c,bool vent){
 var p=c.player;var cam=p.viewCamera;var f=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
 var late=p.GetType().GetMethod("LateUpdate",f);var t=c.GetType();
 Vector3 D(float x,float z)=>new Vector3(x,0,-z);
 var goals=vent?new[]{D(20,0),D(26,0),D(26,12),D(10,12),D(10,36),D(54,36),D(54,50),D(56.75f,50)}:
 new[]{D(59,152),D(64,152),D(64,176),D(97.8f,176),D(96,180),D(96,196),D(78,195),D(70,195),D(61,197),D(53,197),D(53,200),D(49,200),D(49,196),D(16,196),D(15,178),D(15,169),D(16,152),D(28,153),D(36,153),D(48,152),D(48,136),D(56,136),D(56,120),D(51,120),D(51,124),D(51.96f,124)};
 p.enabled=false;Log("start "+c.Rules.stage+" "+(p.transform.position-o));
 string folder="artifacts/"+(vent?"HingeRun":"IcePipe")+"/";Directory.CreateDirectory(folder);
var rt=RenderTexture.GetTemporary(960,540,24);var tex=new Texture2D(960,540,TextureFormat.RGB24,false);
bool deadFrame=false;int count=0;bool recording=false;FileStream outFile=null;
void StopFilm(){if(recording){AudioRenderer.Stop();outFile.Dispose();recording=false;Log("end "+count);}}
void Frame(){
if(count%12==0){
foreach(var src in Object.FindObjectsByType<AudioSource>(FindObjectsSortMode.None))
 if(src.isPlaying && (src.name=="Rotary alarm spill" || src.name=="Winter"))Log("sound "+src.name+" "+src.volume+" "+src.time);
string heard="";foreach(var a in c.monster.GetComponentsInChildren<AudioSource>())if(a.name.Contains("contact"))heard+=a.name+" "+a.time.ToString("F2")+" ";Log(heard);}if(count%12==0)Log("frame "+count+" "+c.PursuerDistance+" grip="+c.GrateGrip+" reach="+c.ExitReach+" pinned="+c.Pinned);
if(!recording){recording=AudioRenderer.Start();outFile=File.Create(folder+"mix.f32");Log("record "+recording+" "+AudioSettings.outputSampleRate+" "+AudioSettings.speakerMode);}
int n=AudioRenderer.GetSampleCountForCaptureFrame()*2;
if(n>0){using(var samples=new NativeArray<float>(n,Allocator.Temp)){
AudioRenderer.Render(samples);var bytes=new byte[n*4];System.Buffer.BlockCopy(samples.ToArray(),0,bytes,0,bytes.Length);outFile.Write(bytes,0,bytes.Length);}}
if(c.Rules.stage==Stage.Dead){if(!deadFrame){deadFrame=true;var save=RenderTexture.active;RenderTexture.active=rt;GL.Clear(true,true,Color.black);tex.ReadPixels(new Rect(0,0,960,540),0,0,false);RenderTexture.active=save;File.WriteAllBytes(folder+count.ToString("D4")+".jpg",tex.EncodeToJPG());count++;return;}
var prevTex=RenderTexture.active;RenderTexture.active=hud.GetComponent<UnityEngine.UIElements.UIDocument>().panelSettings.targetTexture;tex.ReadPixels(new Rect(0,0,960,540),0,0,false);RenderTexture.active=prevTex;
File.WriteAllBytes(folder+count.ToString("D4")+".jpg",tex.EncodeToJPG(95));count++;return;
}
var old=RenderTexture.active;var before=cam.targetTexture;cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,960,540),0,0,false);RenderTexture.active=old;cam.targetTexture=before;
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
 float x=(p.transform.position-o).x;
 var trip=t.GetMethod("NearbyTrip",f).Invoke(c,null);
 if(trip!=null && ((i==1&&x>24.35f)||(i==5&&x>52.2f))){
 if(i==1){
 for(int k=0;k<6;k++){cam.transform.localRotation=Quaternion.Euler(0,-3*(k+1),0);elapsed+=1f/24;yield return null;Frame();}
 }
 t.GetMethod("PullTrip",f).Invoke(c,new object[]{trip});Log("PULL "+x);
 if(i==1)for(int k=0;k<22;k++){cam.transform.localRotation=Quaternion.Euler(0,-18+Mathf.SmoothStep(0,18,k/21f),0);elapsed+=1f/24;yield return null;Frame();}
 }
float z=o.z-p.transform.position.z;
float Back(float a,float b,float v)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,a+2.4f,v))*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(b-2.4f,b,v)));
float peek=i==5?Back(14,51,x):i==4?Back(14,34,z):i==6?Back(37,49,z):0;
cam.transform.localRotation=Quaternion.Euler(-3*peek,180*peek-14*Mathf.SmoothStep(0,1,Mathf.InverseLerp(50,53,x))*(i==5?1:0),0);
 if(i==5&&x>43){
 var settings=hud.GetComponent<UnityEngine.UIElements.UIDocument>().panelSettings;
 var original=settings.targetTexture;
 var panel=new RenderTexture(960,540,24,RenderTextureFormat.ARGB32);
 panel.Create();settings.targetTexture=panel;
 try{
 for(int k=0;k<240;k++){
    elapsed+=1f/24;yield return null;Frame();
    if(k%8==0)Log("grab="+c.DuctGrab+" bite="+c.DuctBite+" stage="+c.Rules.stage+" modal="+hud.IsOpen+" count="+count);
 }
 }finally{settings.targetTexture=original;panel.Release();Object.Destroy(panel);}
 yield break;
 }
 p.Move(new Vector2(Vector3.Dot(d.normalized,p.transform.right),Vector3.Dot(d.normalized,p.transform.forward)),true,Mathf.Min(1f/24,d.magnitude/4.65f));late.Invoke(p,null);
 Time.captureFramerate=24;elapsed+=1f/24;yield return null;var local=p.transform.position-o;Frame();
 }
 Log(i+" "+(p.transform.position-o)+" gap "+c.PursuerDistance.ToString("F1")+" "+c.Rules.stage);
 if(!vent&&i==3){t.GetMethod("PowerRelay",f).Invoke(c,null);Log("relay "+t.GetField("cooling",f).GetValue(c));}

 }
 foreach(var a in Object.FindObjectsByType<HollowCreekTarget>(FindObjectsSortMode.None)){
 if(a.interaction!=(vent?Interaction.Exit:Interaction.Vent)||!a.Available||Vector3.Distance(a.transform.position,cam.transform.position)>2.7f)continue;
 Log("use "+a.label);
 if(!vent){transfer=true;EditorApplication.update+=OnVent;}
 a.Use();Log("stage "+c.Rules.stage);
 if(vent){for(int j=0;j<210;j++){elapsed+=1f/24;yield return null;Frame();if(!c.Busy)break;}Log("finished "+c.Rules.stage+" monster="+c.monster.gameObject.activeSelf);}
 yield break;
 }
 Log("no target");
 }finally{StopFilm();RenderTexture.ReleaseTemporary(rt);Object.Destroy(tex);if(p)p.enabled=true;if(!transfer){Time.captureDeltaTime=prev;EditorApplication.isPaused=true;}}
}}}
