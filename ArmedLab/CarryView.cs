using UnityEngine;
using UnityEditor;
public class CarryView{
public static string Run(){
var q=Object.FindAnyObjectByType<CarryStage>();if(!q)return "missing";
if(!Application.isPlaying){EditorApplication.EnterPlaymode();return "start";}
var c=q.lens;var rt=new RenderTexture(512,512,24);var old=RenderTexture.active;var size=c.orthographicSize;
c.targetTexture=rt;c.orthographicSize=.64f;
for(int i=2;i<=3;i++){
q.Select(i);q.actor.Update(.35f);q.Follow();
var skin=q.actor.GetComponentInChildren<SkinnedMeshRenderer>();var obj=new GameObject();obj.transform.SetParent(skin.transform,false);var m=new Mesh();skin.BakeMesh(m);obj.AddComponent<MeshFilter>().sharedMesh=m;obj.AddComponent<MeshRenderer>().sharedMaterial=skin.sharedMaterial;skin.enabled=false;var center=q.transform.position+Vector3.up*1.32f;
c.transform.position=center+new Vector3(i==2?0:2,0,4);c.transform.LookAt(center);c.Render();RenderTexture.active=rt;
var tex=new Texture2D(512,512);tex.ReadPixels(new Rect(0,0,512,512),0,0);tex.Apply();System.IO.File.WriteAllBytes("ArmedLab/carry"+i+".png",tex.EncodeToPNG());Object.DestroyImmediate(tex);skin.enabled=true;Object.DestroyImmediate(obj);Object.DestroyImmediate(m);}
c.orthographicSize=size;c.targetTexture=null;RenderTexture.active=old;rt.Release();Object.DestroyImmediate(rt);
q.Select(2);return "finger "+q.actor.GetBoneTransform(HumanBodyBones.LeftIndexProximal);
}}



