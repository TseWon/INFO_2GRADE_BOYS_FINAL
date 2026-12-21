using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Linq;
using System.Collections.Generic;
using FacilityEscape;
public class InstallSwitchback {
 [System.Serializable] public class Part { public string m,group; public float x,y,z,w,h,d; public bool solid; }
 [System.Serializable] public class Parts { public Part[] parts; }
 public static string Run(){
 var c=Object.FindAnyObjectByType<MultiEscapeCampaign>();
 var s=c.gameObject.scene;
 var h=c.transform.Find("03_Pursuit");
 if(!Application.isPlaying && h.Find("Switchback") && h.Find("Switchback").childCount==2 && !h.Find("LegacyRoute_Disabled"))Object.DestroyImmediate(h.Find("Switchback").gameObject);
 if(Application.isPlaying||h.Find("Switchback")||s.name!="MultiScene1")return "wrong scene or already installed";
 var parts=Newtonsoft.Json.JsonConvert.DeserializeObject<Parts>(System.IO.File.ReadAllText("AgentScripts/Switchback.json")).parts;
 var f=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/MultiplayerCampaign/Models/Switchback.fbx");
 if(!EditorSceneManager.SaveScene(s,"tmp/BeforeSwitchback"+System.DateTime.Now.ToString("yyyyMMddHHmmss")+".unity",true))return "backup failed";
 Transform Group(string name,Transform parent){var t=new GameObject(name).transform;t.SetParent(parent,false);return t;}
 var root=Group("Switchback",h);
 var shell=Object.Instantiate(f,root,false).transform;shell.name="Shell";
 var gate=Group("DropShutter",root);
 var mats=parts.Select(p=>p.m).Distinct().ToDictionary(n=>n,n=>AssetDatabase.LoadAssetAtPath<Material>("Assets/MultiplayerCampaign/Materials/"+n+".mat"));
 var rs=shell.GetComponentsInChildren<Renderer>();
 if(rs.Length!=parts.Length||mats.Values.Any(m=>!m)){Object.DestroyImmediate(root.gameObject);return "import mismatch "+rs.Length+"/"+parts.Length;}
 foreach(var r in rs){
 var p=parts[int.Parse(r.name.Substring(7))]; r.sharedMaterial=mats[p.m];
 var pos=new Vector3(p.x,p.y,p.z);var size=new Vector3(p.w,p.h,p.d);
 if(Vector3.Distance(r.bounds.center,pos)>.04f||Vector3.Distance(r.bounds.size,size)>.05f){var msg=r.name+" "+r.bounds+" vs "+pos+size;Object.DestroyImmediate(root.gameObject);return msg;}
 if(p.group=="Shutter")r.transform.SetParent(gate,true);
 if(p.solid){var box=Group("Collision",root).gameObject.AddComponent<BoxCollider>();box.transform.position=pos;box.size=size;}
 }
 var stop=gate.gameObject.AddComponent<BoxCollider>();stop.center=new Vector3(-15,1.8f,26);stop.size=new Vector3(.22f,3.6f,3.9f);
 var keep="DualSwitchGate RoleSwitch GateInstructions BoostWall WallInstructions RopeLabel LandingA LandingB FinalExit RescueRope ClimbHeadroom".Split(' ');
 var old=Group("LegacyRoute_Disabled",h);
 old.gameObject.SetActive(false);
 foreach(var t in h.Cast<Transform>().ToArray()){
 if(t==old||t==root||t.name=="ExpandedChase")continue;
 if(keep.Contains(t.name)||t.name.StartsWith("Target_")||t.name=="PracticalLight"&&t.position.z>40)t.position+=Vector3.left*36;
 else if(t.name!="PracticalLight")t.SetParent(old,true);
 }
 var ex=h.Find("ExpandedChase");
 foreach(var t in ex.Cast<Transform>().ToArray())if(!t.name.StartsWith("Target_")&&!t.name.StartsWith("DeviceLabel_"))t.SetParent(old,true);
 void Device(int i,float x,float z,float yaw){
 var a=c.targets[i].transform;var b=ex.Find("DeviceLabel_"+i);
 var rot=Quaternion.Euler(0,yaw,0);var offset=b.position-a.position;
 a.position=new Vector3(x,a.position.y,z);b.position=a.position+rot*offset;
 a.rotation=rot*a.rotation;b.rotation=rot*b.rotation;}
 Device(13,-1.7f,30,-90);Device(14,-21.68f,37.7f,-90);
 Device(15,-9,39.68f,0);Device(16,-25,39.68f,0);
 var path=new List<Transform>();var route=Group("Route",root);
 void P(float x,float z,float y=0){var t=Group("Node"+path.Count,route);t.position=new Vector3(x,y,z);path.Add(t);}
 P(0,9);P(1.8f,12);P(1.8f,18);P(0,20);P(.89f,24);P(.89f,27.5f);P(-.88f,31);P(-.88f,34.4f);P(0,38);P(-4,37.05f);P(-8,37.05f);P(-12,38);P(-12,30);P(-20,30);P(-19,32.5f);P(-19,35.5f);P(-20,38);P(-25,38.9f);P(-30,38.9f);P(-36,38);P(-36,41);P(-36,50.5f);P(-36,52,2.9f);P(-36,54);P(-36,63);
 c.pursuitRoute=path.ToArray();EditorUtility.SetDirty(c);
 var lamps=h.Cast<Transform>().Where(t=>t.name=="PracticalLight"&&t.position.z<40).ToArray();
 var spots=new[]{new Vector3(0,3,24),new Vector3(0,3,33),new Vector3(-6,3,38),new Vector3(-12,3,35),new Vector3(-12,3,27),new Vector3(-20,3,30),new Vector3(-20,3,38),new Vector3(-27,3,38),new Vector3(-35,3,38)};
 for(int i=0;i<spots.Length;i++){
 var t=i<lamps.Length?lamps[i]:Object.Instantiate(lamps[0],root);t.position=spots[i];}
 for(int i=3;i<path.Count-1;i++){
 var a=path[i].position;var b=path[i+1].position;
 if(a.y+b.y>0)continue;
 for(float d=.65f;d<Vector3.Distance(a,b);d+=1.6f){
 var dir=(b-a).normalized;
 foreach(int k in new[]{-1,1}){
 var o=GameObject.CreatePrimitive(PrimitiveType.Cube);Object.DestroyImmediate(o.GetComponent<Collider>());
 o.name="Direction";o.transform.SetParent(root,false);
 o.transform.rotation=Quaternion.LookRotation(dir)*Quaternion.Euler(0,-k*52,0);
 o.transform.position=a+dir*d+Vector3.up*.014f+Vector3.Cross(Vector3.up,dir)*k*.14f;
 o.transform.localScale=new Vector3(.065f,.015f,.38f);o.GetComponent<Renderer>().sharedMaterial=mats["WornSafetyPaint"];}}}
 void Sign(string text,Vector3 pos,float yaw){
 var g=Group("Notice",root);g.position=pos;g.rotation=Quaternion.Euler(0,yaw,0);
 var m=g.gameObject.AddComponent<TextMesh>();m.text=text;m.fontSize=64;m.characterSize=.032f;m.anchor=TextAnchor.MiddleCenter;m.color=new Color(1,.72f,.23f);}
 Sign("VENT   /   AUTO CROUCH",new Vector3(-13.84f,1.65f,30),-90);
 Sign("LOCKDOWN",new Vector3(-14.83f,2.4f,26),-90);
 Sign("VENT   >",new Vector3(-12,1.65f,24.18f),180);
 EditorSceneManager.MarkSceneDirty(s);
 return "saved "+EditorSceneManager.SaveScene(s)+" parts "+rs.Length+" route "+path.Count+" gate "+c.teamGate.position+" lights "+lamps.Length;
 }}

