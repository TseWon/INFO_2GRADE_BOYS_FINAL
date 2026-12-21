using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Linq;
public static class FixBounds{
 public static string Run(){
 var s=UnityEngine.SceneManagement.SceneManager.GetSceneByName("MultiScene1");
 if(s.isDirty) EditorSceneManager.SaveScene(s,"tmp/BeforeBounds.unity",true);
 var all=s.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<Transform>(true)).ToArray();
 foreach(var t in all.Where(t=>t.name.StartsWith("Bulkhead_"))){
 var box=t.GetComponent<BoxCollider>();var r=t.GetComponent<Renderer>();
 if(!box||!r)throw new System.Exception(t.name);
 Undo.RecordObject(box,"Fit collision to mesh");box.center=r.localBounds.center;box.size=r.localBounds.size;EditorUtility.SetDirty(box);}
 EditorSceneManager.MarkSceneDirty(s);EditorSceneManager.SaveScene(s);
 var saw=Resources.Load<GameObject>("RuptureSaw").transform;
 return "Station "+all.Single(x=>x.name=="W17_ClueStation").localEulerAngles+" saw "+saw.rotation+" "+saw.localScale+" wall "+all.First(x=>x.name.StartsWith("Bulkhead_")).GetComponent<BoxCollider>().bounds;
 }}
