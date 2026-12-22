using UnityEngine;using UnityEditor;using System.IO;using HollowCreek;
public static class StoreMonitor {public static string Main(){if(Application.isPlaying)return "stop first";
AssetDatabase.Refresh();
string dir="Assets/Festival/StoreModels/",dst="Assets/Festival/Resources/D9/Storage/";
Directory.CreateDirectory(dst);AssetDatabase.Refresh();
foreach(string path in Directory.GetFiles(dir,"*.fbx")){
string key=Path.GetFileNameWithoutExtension(path),prefix=dir+key;

var mat=AssetDatabase.LoadAssetAtPath<Material>(prefix+".mat");if(!mat){mat=new Material(Shader.Find("Standard"));mat.enableInstancing=true;
foreach(string suf in new[]{"_Base.jpg","_Normal.jpg","_Metal.png"}){
string t=prefix+suf;
var imp=(TextureImporter)AssetImporter.GetAtPath(t);
bool normal=suf.Contains("Normal"),metal=suf.Contains("Metal");
if(normal||metal){if(normal)imp.textureType=TextureImporterType.NormalMap;imp.sRGBTexture=false;imp.maxTextureSize=1024;imp.SaveAndReimport();}
mat.SetTexture(normal?"_BumpMap":metal?"_MetallicGlossMap":"_MainTex",AssetDatabase.LoadAssetAtPath<Texture2D>(t));}
mat.EnableKeyword("_NORMALMAP");mat.EnableKeyword("_METALLICGLOSSMAP");mat.SetFloat("_GlossMapScale",.72f);
AssetDatabase.CreateAsset(mat,prefix+".mat");}
var go=new GameObject(key);
try{
var group=go.AddComponent<LODGroup>();var levels=new LOD[2];
var model=AssetDatabase.LoadAssetAtPath<GameObject>(path);
foreach(var filter in model.GetComponentsInChildren<MeshFilter>()){
var part=new GameObject(filter.name);part.transform.SetParent(go.transform,false);
var mesh=filter.sharedMesh;part.AddComponent<MeshFilter>().sharedMesh=mesh;var r=part.AddComponent<MeshRenderer>();r.sharedMaterial=mat;
var b=mesh.bounds;var s=b.size;part.transform.localScale=new Vector3(1/s.x,1/s.y,1/s.z);part.transform.localRotation=filter.transform.rotation;part.transform.localPosition=Vector3.up*.5f-part.transform.localRotation*Vector3.Scale(b.center,part.transform.localScale);
int i=filter.name.Contains("High")?0:1;levels[i]=new LOD(i==0?.16f:.012f,new Renderer[]{r});}
if(levels[0].renderers==null||levels[1].renderers==null)return "bad lod "+key;
group.SetLODs(levels);group.RecalculateBounds();
PrefabUtility.SaveAsPrefabAsset(go,dst+key+".prefab");File.AppendAllText("artifacts/store-build.txt",key+"\n");
}finally{Object.DestroyImmediate(go);}
}AssetDatabase.SaveAssets();return File.ReadAllText("artifacts/store-build.txt");}}
