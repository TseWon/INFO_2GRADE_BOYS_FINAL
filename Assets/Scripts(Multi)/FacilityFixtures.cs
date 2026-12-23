using UnityEngine;

namespace FacilityEscape
{
    public static class FacilityFixtures
    {
        public const string Path="Foundry/Fixtures/";
        public static void Fit(GameObject obj,string key)
        {
            var mesh=Resources.Load<Mesh>(Path+key);
            if(!mesh) return;
            var r=obj.GetComponent<MeshRenderer>();
            obj.GetComponent<MeshFilter>().sharedMesh=mesh;
            var mats=new Material[mesh.subMeshCount];
            mats[0]=r.sharedMaterial;
            if(mats.Length>1)mats[1]=Resources.Load<Material>(Path+"Gunmetal");
            if(mats.Length>2)mats[2]=Resources.Load<Material>(Path+"Machined");
            r.sharedMaterials=mats;
        }

        public static string Panel(Vector3 size)
        {
            if(size.x>=3 && size.z>=3)return "Deck";
            if(size.y>=2 && Mathf.Max(size.x,size.z)>1)
                return size.x>size.z?"WallFront":"WallSide";
            if(size.y>=1)return "Strut";
            if(size.x>=1 && size.z>=1)return size.y>.4f?"Console":"Worktop";
            if(size.x>.95f && size.z>.95f)return "Tile";
            if(size.z>1||size.x>1)return "Track";
            return "Marker";
        }
    }
}
