using UnityEngine;
using System.Linq;
public class ExitLook{
public static string Run(){
var all=UnityEngine.SceneManagement.SceneManager.GetSceneByName("MultiScene1").GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).ToArray();
var t=all.Single(a=>a.name=="ExitSign");
return string.Join("\n",all.Where(a=>a.GetComponent<Renderer>() && a.GetComponent<Renderer>().enabled && a.GetComponent<Renderer>().bounds.Intersects(new Bounds(t.position,new Vector3(1,3,.95f)))).Take(15).Select(a=>a.parent?.name+"/"+a.name+" "+a.position+" "+a.eulerAngles.y+" "+(a.GetComponent<Renderer>() ? a.GetComponent<Renderer>().bounds.ToString() : "")));}}


