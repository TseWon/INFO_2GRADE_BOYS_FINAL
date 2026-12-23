using UnityEngine;
namespace FacilityEscape
{
    public static class PursuitArchitecture
    {
        public const string Folder="Foundry/Pursuit/";
        public static readonly string[] Finishes={"Carbon","OxideEnamel","BrushedSteel","Vermilion","IceStrip"};

        public static void Fit(GameObject surface,string model)
        {
            Mesh mesh=Resources.Load<Mesh>(Folder+model);
            if(!mesh)throw new System.InvalidOperationException("Missing pursuit panel "+model);
            var mats=new Material[mesh.subMeshCount];
            for(int i=0;i<mats.Length;i++)
                mats[i]=Resources.Load<Material>(Folder+Finishes[i]);
            surface.GetComponent<MeshFilter>().sharedMesh=mesh;
            surface.GetComponent<MeshRenderer>().sharedMaterials=mats;
        }
    }
}
