using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Linq;
public class MountDrive{
public static string Run(){
AssetDatabase.Refresh();
string p="Assets/MultiplayerCampaign/Models/PressureDrive";
var f=AssetDatabase.LoadAssetAtPath<GameObject>(p+".fbx");
var tex=AssetDatabase.LoadAssetAtPath<Texture2D>(p+".png");
if(!f||!tex)return "missing";
var mesh=f.GetComponentInChildren<MeshFilter>().sharedMesh;
if(mesh.vertexCount>100000)return "too heavy";
var mat=new Material(Shader.Find("Standard"));mat.mainTexture=tex;mat.SetFloat("_Glossiness",.32f);
AssetDatabase.CreateAsset(mat,p+".mat");
Material M(string n)=>AssetDatabase.LoadAssetAtPath<Material>("Assets/MultiplayerCampaign/Materials/"+n+".mat");
var root=new GameObject("SawStations").transform;

string report="";
foreach(float z in new[]{24.6f,40.2f,59.65f}){
int d=z==40.2f?-1:1;
var t=new GameObject("Station "+z).transform;t.SetParent(root,false);t.position=new Vector3(-4.9f*d,0,z);t.rotation=Quaternion.Euler(0,d*90,0);
void Box(string n,float x,float y,float depth,float w,float ht,float len,string m){
var a=GameObject.CreatePrimitive(PrimitiveType.Cube);a.name=n;Object.DestroyImmediate(a.GetComponent<Collider>());a.transform.SetParent(t,false);a.transform.localPosition=new Vector3(x,y,depth);a.transform.localScale=new Vector3(w,ht,len);a.GetComponent<Renderer>().sharedMaterial=M(m);}
Box("Recess",0,1.78f,.015f,.88f,2,.05f,"OxidizedSteel");
foreach(int i in new[]{-1,1}){
Box("Guide",i*.39f,1.78f,.08f,.08f,2,.12f,"OxidizedSteel");
for(int k=0;k<5;k++)Box("Mark",i*.39f,1+k*.34f,.145f,.081f,.14f,.016f,"WornSafetyPaint");}
var a1=(GameObject)PrefabUtility.InstantiatePrefab(f,t);a1.transform.localPosition=new Vector3(0,2.28f,.20f);
var r=a1.GetComponentInChildren<Renderer>();r.sharedMaterial=mat;
report+=r.bounds.ToString();}
var prefab=PrefabUtility.SaveAsPrefabAsset(root.gameObject,"Assets/Resources/SawStations.prefab");Object.DestroyImmediate(root.gameObject);
return mesh.vertexCount+" "+report+" saved="+prefab.name;}}



