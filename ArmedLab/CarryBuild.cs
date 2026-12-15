using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Linq;
public class CarryBuild{
public static string Run(){
if(EditorApplication.isPlaying){EditorApplication.ExitPlaymode();return "stop";}
const string d="Assets/CarryQA/";
if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return "cancel";
if(!AssetDatabase.CopyAsset("Assets/ArmedQA/ArmedQA.unity",d+"CarryQA.unity"))return "exists";
var s=EditorSceneManager.OpenScene(d+"CarryQA.unity");
var o=Object.FindAnyObjectByType<ArmedStage>();var q=o.gameObject.AddComponent<CarryStage>();
q.lens=o.lens;q.grid=o.grid;q.actor=o.actor;q.walk=o.walk;
Object.DestroyImmediate(o.prop.gameObject);Object.DestroyImmediate(o);
q.prop=new GameObject("Painted Visual").transform;
var model=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(d+"Visual.fbx"),q.prop);
var r=model.GetComponentInChildren<MeshRenderer>();
var mat=new Material(Shader.Find("Standard"));mat.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(d+"Graphite.png");mat.SetFloat("_Glossiness",.28f);AssetDatabase.CreateAsset(mat,d+"Graphite.mat");r.sharedMaterial=mat;
var v=r.GetComponent<MeshFilter>().sharedMesh.vertices;
float sign=Mathf.Sign(v.Select(p=>r.transform.TransformPoint(p)).Where(p=>p.y<r.bounds.min.y+.04f).Average(p=>p.x));
if(sign<0)model.transform.Rotate(Vector3.up,180,Space.World);
model.transform.localScale*=.88f/r.bounds.size.x;model.transform.position-=r.bounds.center;
q.prop.gameObject.SetActive(false);
EditorSceneManager.SaveScene(s);
return r.bounds.size+" "+sign+" "+mat.mainTexture.name+" fingers "+q.actor.GetBoneTransform(HumanBodyBones.LeftIndexProximal);
}}
