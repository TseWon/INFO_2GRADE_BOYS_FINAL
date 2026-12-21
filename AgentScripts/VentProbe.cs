using UnityEngine;
using FacilityEscape;
public class VentProbe{
public static string Run(){
var c=Object.FindAnyObjectByType<MultiEscapeCampaign>();
if(!Application.isPlaying||c.State.chapter!=EscapeChapter.Chair||c.game.Lan.IsBusy)return "not idle";
var t=c.transform.Find("03_Pursuit/Switchback/DropShutter");
var walk=c.playerA.GetComponent<MultiEscapeWalk>();
var motor=walk.GetComponent<CharacterController>();
var tr=walk.transform;
var state=c.State;
var start=tr.position;
string msg="";
try{
state.chapter=EscapeChapter.Chase;state.shutterAt=1;
foreach(var age in new[]{0,.29,.58}){
state.chaseElapsed=1+age;c.SendMessage("LateUpdate");Physics.SyncTransforms();
msg+=t.position.y+" blocked="+Physics.CheckSphere(new Vector3(-15,.7f,26),.2f)+" ";}
tr.position=new Vector3(-13.5f,0,30);walk.SendMessage("Update");motor.enabled=true;
for(int i=0;i<60;i++){motor.Move(Vector3.left*.1f+Vector3.down*.015f);walk.SendMessage("Update");if(i==22)msg+="ventH="+motor.height;}
return msg+" end="+tr.position+" height="+motor.height+" replicated="+JsonUtility.FromJson<CampaignState>(JsonUtility.ToJson(state)).shutterAt;
}finally{motor.enabled=false;tr.position=start;state.chapter=EscapeChapter.Chair;state.chaseElapsed=0;state.shutterAt=-1;walk.SendMessage("Update");c.SendMessage("LateUpdate");}
}}
