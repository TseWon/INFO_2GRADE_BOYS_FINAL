using UnityEngine;
using UnityEditor;
using UnityEngine.SceneManagement;
using HollowCreek;
public static class CheckLab {
 public static string Main() { AssetDatabase.ImportAsset("Assets/Festival/Resources/D9/BreachRoof.fbx",ImportAssetOptions.ForceSynchronousImport);var asset=Resources.Load<GameObject>("D9/BreachRoof");string s="";foreach(string key in new[]{"Roof","Void","Shaft"}){var t=asset.transform.Find(key);var m=t.GetComponent<MeshFilter>().sharedMesh; s+=key+" "+t.rotation+" "+t.lossyScale+" "+m.bounds.center;foreach(var p in new[]{new Vector3(0,1,6),new Vector3(0,1,-3.6f),new Vector3(116,1,0),new Vector3(60,1,3),new Vector3(5,1,-22),new Vector3(46,1,0),new Vector3(125,1,0),new Vector3(81,1,-2),new Vector3(86,1,8.4f)}){object[] args={new Ray(p,Vector3.up),m,t.localToWorldMatrix,null};var f=typeof(HandleUtility).GetMethod("IntersectRayMesh",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static);if((bool)f.Invoke(null,args))s+=p+" hit "+((RaycastHit)args[3]).point.y;}}return s; }
}
