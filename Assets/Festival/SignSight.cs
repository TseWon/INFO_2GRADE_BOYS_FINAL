using UnityEngine;
namespace HollowCreek
{
    public sealed class SignSight : MonoBehaviour
    {
        Renderer textSurface;
        Camera eye;
        void Awake(){textSurface=GetComponent<Renderer>();}
        void LateUpdate(){
            if(!eye || !eye.isActiveAndEnabled)eye=Camera.main;
            if(!eye || !textSurface)return;
            var delta=textSurface.bounds.center-eye.transform.position;
            textSurface.forceRenderingOff=delta.sqrMagnitude>625 ||
                (delta.magnitude>.18f && Physics.Raycast(eye.transform.position,delta.normalized,
                    delta.magnitude-.18f,~0,QueryTriggerInteraction.Ignore));
        }
    }
}
