using UnityEngine;
using System.Linq;
using FacilityEscape;
public class TestExtended{
public static string Run(){
var c=Object.FindAnyObjectByType<MultiEscapeCampaign>();var route=c.pursuitRoute;
Physics.SyncTransforms();
var blocks=new System.Collections.Generic.HashSet<string>();float total=0;int n=0;
for(int i=3;i<route.Length;i++){
var a=route[i-1].position;var b=route[i].position;
var d=Vector3.Distance(a,b);total+=d;
for(float k=0;k<d;k+=.12f){
var p=Vector3.Lerp(a,b,k/d);
if(p.z<20.6||p.z>50&&p.z<54)continue;
n++;
bool low=MultiEscapeCampaign.AtVent(p);
foreach(var t in Physics.OverlapCapsule(p+Vector3.up*.29f,p+Vector3.up*(low?.74f:1.53f),.22f,~0,QueryTriggerInteraction.Ignore))
 if(!t.transform.IsChildOf(c.teamGate))blocks.Add(t.name+t.bounds.center);
if(!Physics.Raycast(p+Vector3.up*.3f,Vector3.down,.45f))blocks.Add("gap "+p);
}}
var vent=new Vector3(-21,0,24);
return "samples="+n+" length="+total+" blocks="+string.Join("|",blocks.Take(12))+" ventRoof="+Physics.CheckSphere(vent+Vector3.up*1.55f,.2f)+" shutter="+Physics.CheckSphere(new Vector3(-12,1,21.8f),.1f)+" anim="+MultiEscapeCampaign.ShutterDrop(0)+"/"+MultiEscapeCampaign.ShutterDrop(.29)+"/"+MultiEscapeCampaign.ShutterDrop(.58)+" targets="+string.Join(",",c.targets.Skip(7).Select(t=>t.gameObject.activeInHierarchy+" "+t.transform.position))+" landing="+c.landingA.position+" lights="+c.alarmLights.Count(t=>t==null);}}

