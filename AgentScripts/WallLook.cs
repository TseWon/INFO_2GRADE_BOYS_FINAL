using UnityEngine;
using UnityEditor;
using System.Linq;
public class WallLook{
public static string Run(){
var s=UnityEngine.SceneManagement.SceneManager.GetSceneByName("MultiScene1");
return "selected "+Selection.activeTransform+" dirty "+s.isDirty+"\n"+string.Join("\n",s.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Renderer>(true)).Where(r=>r.bounds.size.y>2.8f&&r.bounds.center.z>0&&r.bounds.center.z<6).Select(r=>r.name+" "+r.transform.position+" "+r.transform.eulerAngles+" "+r.transform.localScale+" "+r.sharedMaterial.name).Take(24));}}
