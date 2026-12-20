using UnityEngine;
namespace HollowCreek
{
    public sealed class SignSight : MonoBehaviour
    {
        Renderer textSurface;
        internal Renderer backing;
        Camera eye;
        void Awake(){textSurface=GetComponent<Renderer>();}
        void LateUpdate(){
            if(!eye || !eye.isActiveAndEnabled)eye=Camera.main;
            if(!eye || !textSurface)return;
            var delta=textSurface.bounds.center-eye.transform.position;
            float distance=delta.magnitude;
            textSurface.forceRenderingOff=distance>25 || Vector3.Dot(delta,eye.transform.forward)<=0 ||
                (distance>.05f && Physics.Raycast(eye.transform.position,delta.normalized,
                    distance-.05f,~0,QueryTriggerInteraction.Ignore));
            if(backing)backing.forceRenderingOff=textSurface.forceRenderingOff;
        }
    }
}
