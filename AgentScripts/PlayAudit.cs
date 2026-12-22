using UnityEngine;
using System.Linq;
using FacilityEscape;
public class PlayAudit{
public static string Run(){
 var c=Object.FindAnyObjectByType<MultiEscapeCampaign>();
 if(!Application.isPlaying||!c||c.game.Lan.IsBusy)return "wait";
 var s=c.State;
 var path=c.pursuitRoute;
 var log="room "+c.teamGate.position+" vent "+path[12].position+path[13].position+" arrows "+c.GetComponentsInChildren<Renderer>().Count(t=>t.name=="Route chevron")+" relics "+string.Join(",",c.targets.Take(3).Select(t=>string.Join("/",t.GetComponentsInChildren<MeshFilter>(true).Where(m=>m.name.Contains("Relic")).Select(m=>m.name+m.GetComponent<Renderer>().bounds.size))))+" alpha "+string.Join(",",c.playerA.GetComponentsInChildren<Renderer>(true).Where(r=>r.sharedMaterial&&r.sharedMaterial.HasProperty("_Color")).Select(r=>r.sharedMaterial.color.a).Distinct());
 var p=c.playerA.transform; var old=p.position;var walk=p.GetComponent<MultiEscapeWalk>();var motor=p.GetComponent<CharacterController>();
 try{
 s.chapter=EscapeChapter.Chase;s.chaseElapsed=24;s.shutterAt=20;s.killerDistance=15;
 c.SendMessage("LateUpdate");Physics.SyncTransforms();
 log+=" size "+c.killer.localScale+" skin "+(c.killer.GetComponentInChildren<SkinnedMeshRenderer>()!=null)+" shutter "+Physics.CheckSphere(new Vector3(-12,1,21.8f),.2f)+" music "+string.Join(",",c.GetComponents<AudioSource>().Where(a=>a.clip).Select(a=>a.clip.name+a.isPlaying));
 p.position=new Vector3(-12,0,24);motor.enabled=true;
 for(int i=0;i<140;i++){walk.SendMessage("Update");motor.Move(new Vector3(-.1f,-.02f,0));}
 log+=" travel "+p.position+" height "+motor.height;
 s.chapter=EscapeChapter.SafeRoom;s.roomTime=179.95;c.Rules.Advance(.08);c.SendMessage("LateUpdate");
 return log+" timeout "+s.chapter+" scare "+c.killer.gameObject.activeSelf;
 }finally{motor.enabled=false;p.position=old;walk.SendMessage("Update");c.Rules.Restore(new CampaignState());c.SendMessage("LateUpdate");}
}}
