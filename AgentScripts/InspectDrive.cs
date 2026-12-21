using UnityEngine;
using UnityEditor;
using System.Linq;
public class InspectDrive{
public static string Run(){
AssetDatabase.Refresh();
var s=UnityEngine.SceneManagement.SceneManager.GetSceneByName("MultiScene1");
if(!s.isLoaded)s=UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scene/MultiScene1.unity",UnityEditor.SceneManagement.OpenSceneMode.Additive);
var saw=Object.Instantiate(Resources.Load<GameObject>("RuptureSaw"));
var b=saw.GetComponentsInChildren<Renderer>()[0].bounds;
foreach(var r in saw.GetComponentsInChildren<Renderer>())b.Encapsulate(r.bounds);
Object.DestroyImmediate(saw);
return b+"\n"+string.Join("\n",s.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Collider>(true)).Where(c=>new[]{24.6f,40.2f,59.65f}.Any(z=>c.bounds.min.z<=z&&c.bounds.max.z>=z)&&c.bounds.max.y>1&&c.bounds.min.y<2&&Mathf.Abs(c.bounds.center.x)<8).Select(c=>c.name+" "+c.bounds).Take(16));}}
