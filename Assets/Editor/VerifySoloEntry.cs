using UnityEditor;
using UnityEngine;
using HollowCreek;
using System.Reflection;
public static class VerifySoloEntry {
 public static void Run(){
 foreach(bool vent in new[]{false,true}){
 var map=Object.Instantiate(Resources.Load<GameObject>(vent?"D9/EscapeDuct":"D9/EscapePumpLab")).transform;
 map.position=new Vector3(-140,0,-120);
 foreach(var r in map.GetComponentsInChildren<MeshRenderer>()){
 var k=r.name.Split('.')[0];
 if(k=="Shell"||k=="Deck"||k=="Lid")r.gameObject.AddComponent<MeshCollider>().sharedMesh=r.GetComponent<MeshFilter>().sharedMesh;
 }
 var entry=(Vector3)typeof(HollowCreekCampaign).GetMethod("EscapeEntry",BindingFlags.NonPublic|BindingFlags.Static).Invoke(null,new object[]{map,vent});
 var obj=new GameObject("Test capsule");obj.transform.position=entry;
 var cc=obj.AddComponent<CharacterController>();cc.height=vent?1.3f:1.88f;cc.radius=.3f;cc.center=Vector3.up*cc.height*.5f;cc.skinWidth=.025f;cc.stepOffset=.27f;
 Physics.SyncTransforms();
 for(int i=0;i<30;i++)cc.Move(Vector3.down*.035f);
 var start=obj.transform.position;
 for(int i=0;i<90;i++)cc.Move(Vector3.forward*.06f+Vector3.down*.025f);
 var side=obj.transform.position;
 Debug.Log("ENTRY_TEST "+map.name+" spawn "+entry+" settled "+start+" side "+side+" grounded "+cc.isGrounded+" pad "+(map.Find("Entry support")!=null));
 if(!cc.isGrounded || Mathf.Abs(side.z-entry.z)>3 || map.Find("Entry support")!=null)throw new System.Exception("Entry collision failed");
 for(int i=0;i<150;i++)cc.Move(Vector3.back*.06f+Vector3.down*.025f);
 Debug.Log("OTHER_SIDE "+obj.transform.position);
 if(!cc.isGrounded || Mathf.Abs(obj.transform.position.z-entry.z)>3)throw new System.Exception("Opposite wall");
 cc.enabled=false;obj.transform.position=entry;cc.enabled=true;
 for(int i=0;i<135;i++)cc.Move(Vector3.right*.06f+Vector3.down*.04f);
 Debug.Log("RUN_TEST "+obj.transform.position+" grounded "+cc.isGrounded);
 if(!cc.isGrounded || obj.transform.position.x-entry.x<7)throw new System.Exception("Blocked route");
 Object.DestroyImmediate(obj);Object.DestroyImmediate(map.gameObject);
 }
 }}

