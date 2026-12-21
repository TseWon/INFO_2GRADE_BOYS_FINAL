using UnityEngine;
namespace HollowCreek
{
    internal static class ReviewedProps
    {
        public static GameObject Create(string key,Transform parent)
        {
            var path="D9/Reviewed/"+key;
            var prefab=Resources.Load<GameObject>(path);
            var texture=Resources.Load<Texture2D>(path);
            if(!prefab || !texture)return null;
            var model=Object.Instantiate(prefab,parent,false);
            var mat=new Material(Resources.Load<Material>("D9/Sleeve"));
            mat.color=Color.white;
            mat.mainTexture=texture;
            mat.mainTextureScale=Vector2.one;
            bool metal=key=="Cabin"||key=="Door"||key=="Grille"||key=="AUG"||key=="Carbine";
            mat.SetFloat("_Metallic",metal?.48f:0);
            mat.SetFloat("_Glossiness",metal?.36f:.14f);
            foreach(var r in model.GetComponentsInChildren<Renderer>())r.sharedMaterial=mat;
            model.AddComponent<PropMaterialLifetime>().owned=mat;
            return model;
        }
        public static void Dress(HollowCreekTarget t,Renderer[] desks)
        {
            if(t.interaction==Interaction.Entrance)StationPanels.Pad(t);
            string key=t.interaction switch {
                Interaction.Note1 or Interaction.Note2 or Interaction.Note3 or Interaction.Note4=>"Journal",
                Interaction.Profile=>"Notebook", Interaction.Vent=>"Grille", _=>null
            };
            if(key==null || !t.TryGetComponent<MeshRenderer>(out var old))return;
            var model=Create(key,null);
            if(!model)return;
            var tr=model.transform;
            tr.position=old.bounds.center;
            tr.rotation=key=="Journal"?Quaternion.identity:key=="Grille"?Quaternion.Euler(0,-90,0):Quaternion.Euler(-90,0,0);
            tr.localScale=Vector3.one*(key=="Grille"?1.5f:key=="Journal"?.46f:.4f);
            if(key=="Journal"){
                float bottom=float.PositiveInfinity;
                foreach(var part in model.GetComponentsInChildren<MeshRenderer>())
                    bottom=Mathf.Min(bottom,part.bounds.min.y);
                foreach(var desk in desks){
                    var b=desk.bounds;
                    var p=tr.position;
                    if(float.IsInfinity(bottom)||p.y<b.max.y||p.y-b.max.y>.45f||
                       p.x<b.min.x||p.x>b.max.x||p.z<b.min.z||p.z>b.max.z)continue;
                    tr.position+=Vector3.up*(b.max.y+.002f-bottom);
                    break;
                }
            }
            tr.SetParent(t.transform,true);
            old.enabled=false;
        }
    }
}
