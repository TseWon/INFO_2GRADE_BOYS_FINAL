using UnityEngine;using UnityEditor;using System.Linq;
public class EyeMap{public static string Main(){
var model=Resources.Load<GameObject>("D9/Marrow/Marrow");var r=model.GetComponentInChildren<SkinnedMeshRenderer>(true);
var mat=model.transform.worldToLocalMatrix*r.localToWorldMatrix;
var mesh=Resources.Load<Mesh>("D9/Marrow/ArticulatedMarrow");
var t=new Texture2D(2,2);t.LoadImage(System.IO.File.ReadAllBytes("Assets/Festival/Resources/D9/Marrow/Albedo.png"));
var v=mesh.vertices.Select(p=>mat.MultiplyPoint3x4(p)).ToArray();var tex=mesh.uv;var tri=mesh.triangles;
var map=new Texture2D(500,500);var depth=new float[500,500];
for(int k=0;k<tri.Length;k+=3){
int i=tri[k],j=tri[k+1],l=tri[k+2];var a=v[i];if(a.x<1||a.y<1.95f||a.y>2.55f||Mathf.Abs(a.z)>.32f)continue;
for(int u=0;u<=55;u++)for(int w=0;w<=55-u;w++){
var p=a+(v[j]-a)*(u/55f)+(v[l]-a)*(w/55f);var uv=tex[i]+(tex[j]-tex[i])*(u/55f)+(tex[l]-tex[i])*(w/55f);
int x=(int)(250+1000*p.z),y=(int)((p.y-2)*1000);if(x<0||x>=500||y<0||y>=500||depth[x,y]>p.x)continue;
depth[x,y]=p.x;map.SetPixel(x,y,t.GetPixelBilinear(uv.x,uv.y));}}
System.IO.File.WriteAllBytes("artifacts/faceMap.png",map.EncodeToPNG());return string.Join(" ",r.bones.Select(b=>b.name+model.transform.InverseTransformPoint(b.position)));}}
