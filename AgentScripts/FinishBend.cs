using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using FacilityEscape;
public class FinishBend{
public static string Run(){
var c=Object.FindAnyObjectByType<MultiEscapeCampaign>();
var h=c.transform.Find("03_Pursuit");
var b=c.targets[14].transform;
var label=b.parent.Find("DeviceLabel_14");
var delta=35.48f-b.position.z;
b.position+=Vector3.forward*delta;label.position+=Vector3.forward*delta;
var root=h.Find("Switchback");
var text=root.GetComponentsInChildren<TextMesh>();
foreach(var t in text){
if(t.text=="VENT   >")t.text="TURN BACK   /   VENT";
if(t.text=="LOCKDOWN")t.transform.SetParent(root.Find("DropShutter"),true);
}
var s=c.gameObject.scene;EditorSceneManager.MarkSceneDirty(s);
return EditorSceneManager.SaveScene(s)+" "+b.position+" "+label.position;}}
