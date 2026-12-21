using UnityEngine;
using System.Linq;
using FacilityEscape;
public class MapInspect{public static string Run(){
var c=Object.FindAnyObjectByType<MultiEscapeCampaign>();
var h=c.transform.Find("03_Pursuit");
var r=h.Find("Switchback");return string.Join("|",r.Cast<Transform>().Take(6).Select(t=>t.name))+" "+string.Join("|",r.GetComponentsInChildren<Renderer>().Select(t=>t.name).Take(6));}}
