using UnityEngine;using UnityEditor;using System.Linq;using System.Collections.Generic;
public static class ArrivalJaw{ public static string Main(){
var model=Resources.Load<GameObject>("D9/Marrow/Marrow");
var r=model.GetComponentInChildren<SkinnedMeshRenderer>(true);var mesh=Object.Instantiate(r.sharedMesh);
var bones=r.bones;int head=System.Array.FindIndex(bones,b=>b.name=="Head"),jaw=System.Array.FindIndex(bones,b=>b.name=="Jaw");
var v=mesh.vertices;var bw=mesh.boneWeights;var mat=model.transform.worldToLocalMatrix*r.localToWorldMatrix;
var pos=v.ToList();var uv=mesh.uv.ToList();var normal=mesh.normals.ToList();var weights=bw.ToList();
var cut=new float[v.Length];var face=new bool[v.Length];
BoneWeight Rigid(int bone)=>new BoneWeight{boneIndex0=bone,weight0=1};
for(int i=0;i<v.Length;i++){
 var a=mat.MultiplyPoint3x4(v[i]);
 if(a.x<1.109f||a.y<1.94f||a.y>2.275f||Mathf.Abs(a.z-.042f)>.13f)continue;
 face[i]=true;cut[i]=a.y-2.145f-Mathf.Max(0,1.28f-a.x)*.29f;
 weights[i]=Rigid(cut[i]<0?jaw:head);
}
int Edge(int i,int j,bool top){
 float f=cut[i]/(cut[i]-cut[j]);int n=pos.Count;
 pos.Add(Vector3.Lerp(v[i],v[j],f));uv.Add(Vector2.Lerp(uv[i],uv[j],f));normal.Add(Vector3.Lerp(normal[i],normal[j],f).normalized);
 weights.Add(Rigid(top?head:jaw));return n;
}
var tri=mesh.triangles;var result=new List<int>();
for(int i=0;i<v.Length;i++){
 if(!face[i]){cut[i]=.018f;if(bw[i].boneIndex0==jaw)weights[i]=Rigid(head);}
}
for(int t=0;t<tri.Length;t+=3){
 int a=tri[t],b=tri[t+1],c=tri[t+2];
 if((face[a]||face[b]||face[c])&&((cut[a]<0)!=(cut[b]<0)||(cut[a]<0)!=(cut[c]<0))){
 foreach(bool top in new[]{true,false}){
 var poly=new List<int>();
 for(int k=0;k<3;k++){int i=tri[t+k],j=tri[t+(k+1)%3];
 if((cut[i]>=0)==top)poly.Add(i);
 if((cut[i]<0)!=(cut[j]<0))poly.Add(Edge(i,j,top));}
 for(int k=1;k<poly.Count-1;k++)result.AddRange(new[]{poly[0],poly[k],poly[k+1]});}
 }else result.AddRange(new[]{a,b,c});
}
mesh.name="ArrivalMandible";mesh.SetVertices(pos);mesh.SetUVs(0,uv);mesh.SetNormals(normal);
mesh.boneWeights=weights.ToArray();mesh.SetTriangles(result,0);mesh.RecalculateTangents();
AssetDatabase.CreateAsset(mesh,"Assets/Festival/Resources/D9/Marrow/ArrivalMandible.asset");
AssetDatabase.SaveAssets();return "split "+(pos.Count-v.Length)+" vertices";}}
