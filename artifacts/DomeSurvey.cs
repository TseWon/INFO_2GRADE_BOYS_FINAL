using UnityEngine;using UnityEditor.SceneManagement;using System.Linq;
public class DomeSurvey{public static string Main(){
if(Application.isPlaying||UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty)return "busy";
var s=EditorSceneManager.OpenScene("Assets/Scene/SoloScene1.unity");string t="";
foreach(var f in s.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<MeshFilter>(true)).Where(f=>f.name.Contains("dome"))){
var m=f.sharedMesh;t+=f.name+" "+m.vertexCount+" "+m.isReadable+" "+m.subMeshCount+" "+f.GetComponent<Renderer>().sharedMaterial.shader.name+" "+UnityEditor.AssetDatabase.GetAssetPath(m)+" "+f.transform.lossyScale+"\n";
if(f.name.Contains("panels")){var vs=m.vertices.Select(v=>f.transform.TransformPoint(v)).ToArray();var q=new Vector3(-2.7f,11.2f,-55.25f);t+=string.Join(",",vs.Distinct().OrderBy(v=>(v-q).sqrMagnitude).Take(6))+" tris="+m.triangles.Length+"\n";}}
return t;}}
