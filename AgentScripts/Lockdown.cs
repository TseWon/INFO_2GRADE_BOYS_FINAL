using System;
using System.Linq;
using System.Collections.Generic;
using FacilityEscape;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
public static class Lockdown {
 static Material Mat(string n)=>AssetDatabase.LoadAssetAtPath<Material>("Assets/MultiplayerCampaign/Materials/"+n+".mat");
 public static string Run(){
 if(Application.isPlaying)throw new Exception("Play mode");
 var s=UnityEngine.SceneManagement.SceneManager.GetSceneByPath("Assets/Scene/MultiScene1.unity");
 if(!s.isLoaded)s=EditorSceneManager.OpenScene("Assets/Scene/MultiScene1.unity",OpenSceneMode.Additive);
 if(s.isDirty)throw new Exception("Unsaved scene");
 var all=s.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<Transform>(true)).ToArray();
 var c=all.Select(t=>t.GetComponent<MultiEscapeCampaign>()).Single(x=>x!=null);
 var h=c.transform.Find("03_Pursuit");
 if(h.Find("Lockdown"))throw new Exception("Already installed");
 var board=all.Single(t=>t.name=="W17_ClueStation");
 foreach(var n in new[]{"LockdownPartition","RuptureSaw"})AssetDatabase.ImportAsset("Assets/Resources/"+n+".fbx",ImportAssetOptions.ForceSynchronousImport);
 var prefab=Resources.Load<GameObject>("LockdownPartition");
 if(!prefab||!Resources.Load<GameObject>("RuptureSaw"))throw new Exception("Import");
 Undo.RecordObject(board,"Face clue station forward");
 board.localRotation=Quaternion.identity;
 var root=new GameObject("Lockdown").transform;root.SetParent(h,false);
 Undo.RegisterCreatedObjectUndo(root.gameObject,"Build bends");
 foreach(var t in h.GetComponentsInChildren<Transform>(true))
 if(new[]{"EntryServiceIsland","GeneratorIsland","ExitStorageIsland","RouteMarking","SplitRoute","ExitSplit","CrateBand","AbandonedCrate","EscapeRouteStripe"}.Contains(t.name)){
 Undo.RecordObject(t.gameObject,"Retire previous layout");t.gameObject.SetActive(false);}
 var yellow=Mat("WornSafetyPaint");
 void Line(Vector3 a,Vector3 b,float width){
 var o=GameObject.CreatePrimitive(PrimitiveType.Cube);o.name="Guidance";o.transform.SetParent(root,false);
 UnityEngine.Object.DestroyImmediate(o.GetComponent<Collider>());
 o.transform.position=(a+b)/2;o.transform.rotation=Quaternion.LookRotation(b-a);
 o.transform.localScale=new Vector3(width,.014f,Vector3.Distance(a,b));o.GetComponent<Renderer>().sharedMaterial=yellow;}
 void Wall(float z,int side){
 var o=UnityEngine.Object.Instantiate(prefab,root);o.name="Bulkhead_"+z;
 o.transform.position=new Vector3(-side*1.5f,0,z);
 var r=o.GetComponentInChildren<Renderer>();r.sharedMaterial=Mat("OxidizedSteel");
 var box=o.AddComponent<BoxCollider>();box.center=r.localBounds.center;box.size=r.localBounds.size;
 for(int j=-1;j<=1;j++){
 var tip=new Vector3(side*(.95f+j*.42f),1.65f,z-.16f);
 foreach(int k in new[]{-1,1}){
 var bar=GameObject.CreatePrimitive(PrimitiveType.Cube);bar.name="Chevron";bar.transform.SetParent(root,false);
 UnityEngine.Object.DestroyImmediate(bar.GetComponent<Collider>());
 bar.transform.position=tip+new Vector3(-side*.14f,k*.16f,0);
 bar.transform.rotation=Quaternion.Euler(0,0,side*k*41);bar.transform.localScale=new Vector3(.095f,.5f,.025f);
 bar.GetComponent<Renderer>().sharedMaterial=yellow;}}}
 Wall(23.5f,-1);Wall(29.4f,-1);Wall(31.7f,1);Wall(45.4f,-1);Wall(48.3f,1);Wall(56,1);Wall(58.7f,-1);Wall(61.1f,1);
 var path=c.pursuitRoute.Take(3).ToList();
 void P(float x,float z,float y=0){
 var t=new GameObject("Bend_"+path.Count).transform;t.SetParent(root,false);t.position=new Vector3(x,y,z);
 var a=path.Last().position;
 if(a.z>=20&&a.y==0&&y==0)Line(a+Vector3.up*.026f,t.position+Vector3.up*.026f,.09f);
 path.Add(t);}
 P(0,20.8f);P(-3.45f,22.6f);P(-3.45f,24.5f);P(3.55f,25.8f);P(3.55f,27.8f);
 P(-3.45f,28.6f);P(-3.45f,30.2f);P(3.45f,30.9f);P(3.45f,32.45f);P(-3.55f,33.1f);P(-3.55f,36);
 P(3.55f,37.55f);P(3.55f,40);P(0,41.2f);P(0,43.65f);P(-3.25f,44.6f);P(-3.25f,46.3f);P(3.45f,47.4f);P(3.45f,49.4f);
 P(0,50.5f);P(0,52,2.9f);P(0,54);P(3.45f,55.2f);P(3.45f,56.9f);P(-3.45f,57.85f);P(-3.45f,59.5f);P(3.45f,60.3f);P(3.45f,61.85f);P(0,62.65f);
 Undo.RecordObject(c,"Reroute pursuit");c.pursuitRoute=path.ToArray();EditorUtility.SetDirty(c);
 EditorSceneManager.MarkSceneDirty(s);
 if(!EditorSceneManager.SaveScene(s))throw new Exception("Save failed");
 return "Saved "+path.Count+" points. Wall bounds "+root.GetComponentInChildren<Renderer>().bounds+" board "+board.position;
 }}
