using UnityEngine;using UnityEditor;using System.IO;using HollowCreek;using Unity.Collections;public static class DepotEscape {public static string Main(){var first=Object.FindAnyObjectByType<HollowCreekCampaign>();
if(!Application.isPlaying||!first||first.sceneNumber!=3)return "wrong scene";
var o=new Vector3(-140,0,-120);string log="artifacts/DepotEscape.txt";File.WriteAllText(log,"");
var prev=Time.captureDeltaTime;float elapsed=0;
void Log(string msg)=>File.AppendAllText(log,elapsed.ToString("F2")+" "+msg+"\n");
void OnVent(){
 if(!Application.isPlaying){EditorApplication.update-=OnVent;return;}
 var next=Object.FindAnyObjectByType<HollowCreekCampaign>();
 if(!next||next.sceneNumber!=4||!next.player||next.Rules==null||next.Rules.stage!=Stage.Vent)return;
 EditorApplication.update-=OnVent;next.StartCoroutine(Run(next,true));
}
EditorApplication.isPaused=false;Time.captureFramerate=15;first.StartCoroutine(Run(first,false));return "running";
System.Collections.IEnumerator Run(HollowCreekCampaign c,bool vent){
 var p=c.player;var cam=p.viewCamera;var f=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
 var late=p.GetType().GetMethod("LateUpdate",f);var t=c.GetType();
 Vector3 D(float x,float z)=>new Vector3(x,0,-z);
 var goals=vent?new[]{D(20,0),D(26,0),D(26,12),D(10,12),D(10,36),D(54,36),D(54,50),D(56.75f,50)}:
 new[]{D(59,152),D(64,152),D(64,176),D(97.8f,176),D(96,180),D(96,196),D(78,195),D(70,195),D(61,197),D(53,197),D(16,196),D(15,178),D(15,169),D(16,152),D(28,153),D(36,153),D(48,152),D(48,136),D(56,136),D(56,120),D(51,120),D(51,124),D(51.96f,124)};
 p.enabled=false;Log("start "+c.Rules.stage+" "+(p.transform.position-o));
 bool transfer=false;
 try{
 for(int i=0;i<goals.Length;i++){
 float start=elapsed;
 while(true){
 var d=goals[i]+o-p.transform.position;d.y=0;
 if(d.magnitude<.19f)break;
 if(elapsed-start>14||c.Rules.stage==Stage.Dead){Log("STOP "+i+" "+(p.transform.position-o)+" "+c.Rules.stage);yield break;}
 p.transform.rotation=Quaternion.RotateTowards(p.transform.rotation,Quaternion.LookRotation(d),28);
 cam.transform.localRotation=Quaternion.identity;
 p.Move(new Vector2(Vector3.Dot(d.normalized,p.transform.right),Vector3.Dot(d.normalized,p.transform.forward)),true,Mathf.Min(1f/15,d.magnitude/4.65f));late.Invoke(p,null);
 elapsed+=1f/15;yield return null;
 }
 Log(i+" "+(p.transform.position-o)+" gap "+c.PursuerDistance.ToString("F1")+" "+c.Rules.stage);
 if(!vent&&i==3){t.GetMethod("PowerRelay",f).Invoke(c,null);Log("relay "+t.GetField("cooling",f).GetValue(c));}
 if(vent?(i==2||i==5||i==7):(i==2||i==3||i==6||i==12||i==19||i==22)){
 var rt=RenderTexture.GetTemporary(960,540,24);var old=RenderTexture.active;var before=cam.targetTexture;
 cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;var tex=new Texture2D(960,540,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,960,540),0,0);File.WriteAllBytes("artifacts/AfterDepot"+(vent?"Vent":"Run")+i+".jpg",tex.EncodeToJPG(91));cam.targetTexture=before;RenderTexture.active=old;RenderTexture.ReleaseTemporary(rt);Object.Destroy(tex);}
 }
 foreach(var a in Object.FindObjectsByType<HollowCreekTarget>(FindObjectsSortMode.None)){
 if(a.interaction!=(vent?Interaction.Exit:Interaction.Vent)||!a.Available||Vector3.Distance(a.transform.position,cam.transform.position)>2.7f)continue;
 Log("use "+a.label);
 if(!vent){transfer=true;EditorApplication.update+=OnVent;}
 a.Use();Log("stage "+c.Rules.stage);
 if(vent){for(int j=0;j<180;j++){elapsed+=1f/15;yield return null;if(!c.monster.gameObject.activeSelf)break;}Log("finished "+c.Rules.stage+" monster="+c.monster.gameObject.activeSelf);}
 yield break;
 }
 Log("no target");
 }finally{if(p)p.enabled=true;if(!transfer){Time.captureDeltaTime=prev;EditorApplication.isPaused=true;}}
}}}
