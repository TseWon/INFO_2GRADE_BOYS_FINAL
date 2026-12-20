using UnityEngine;
namespace HollowCreek
{
    public sealed class PropMaterialLifetime : MonoBehaviour
    {
        internal Material owned;
        internal Mesh ownedMesh;
        void OnDestroy(){if(ownedMesh)Destroy(ownedMesh);if(owned)Destroy(owned);}
    }
}
