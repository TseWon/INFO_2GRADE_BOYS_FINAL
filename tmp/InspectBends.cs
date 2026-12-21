using UnityEngine;
using UnityEditor;
using FacilityEscape;
using System.Linq;
public static class InspectBends{
 public static string Run(){
 var c=Resources.FindObjectsOfTypeAll<MultiEscapeCampaign>().Single(x=>x.gameObject.scene.name=="MultiScene1");
 Physics.SyncTransforms();
 var p=c.pursuitRoute;float d=0;var hits=new System.Collections.Generic.HashSet<string>();
 for(int i=4;i<p.Length;i++){
 var a=p[i-1].position;var b=p[i].position;d+=Vector3.Distance(a,b);
 if(a.y+b.y>0)continue;
 for(int j=0;j<=40;j++)foreach(var col in Physics.OverlapSphere(Vector3.Lerp(a,b,j/40f)+Vector3.up*1.25f,.39f))
 if(!col.isTrigger)hits.Add(col.name+"@"+i);}
 var w=c.transform.Find("03_Pursuit/Lockdown").GetComponentInChildren<Renderer>();
 return p.Length+" points "+d+"m collisions "+string.Join(",",hits)+" wall "+w.bounds+" board "+c.GetComponentsInChildren<Transform>(true).FirstOrDefault(t=>t.name=="W17_ClueStation")?.eulerAngles;
 }}
