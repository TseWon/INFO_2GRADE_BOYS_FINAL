using UnityEngine;
using System.Linq;
using FacilityEscape;
public class Survey{
public static string Run(){
var c=Object.FindAnyObjectByType<MultiEscapeCampaign>();
return string.Join("|",c.targets.Take(3).Select(t=>t.name+t.transform.position+" text "+t.display.transform.position+" "+string.Join(",",t.GetComponentsInChildren<Renderer>().Select(r=>r.name))))+" killer "+c.killer.localScale+string.Join("|",c.killer.GetComponentsInChildren<MeshFilter>(true).Where(m=>m.name.Contains("Meshy")).Select(m=>m.name+m.sharedMesh.isReadable+m.GetComponent<Renderer>().bounds))+" avatar "+string.Join(",",c.playerA.GetComponentsInChildren<Renderer>(true).Where(r=>r.sharedMaterial).Select(r=>r.sharedMaterial.name+" "+r.sharedMaterial.shader.name).Distinct().Take(12))+" route "+string.Join(" ",c.pursuitRoute.Skip(10).Take(7).Select(x=>x.position));}}
