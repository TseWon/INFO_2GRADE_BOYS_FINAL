using UnityEngine;

namespace HollowCreek
{
    public sealed class ArrivalMoon : MonoBehaviour
    {
        Camera observer;
        Material surface;

        public static void Install(Camera view)
        {
            var shader = Resources.Load<Shader>("D9/ArrivalMoon");
            if (!view || !shader) return;
            var disk = GameObject.CreatePrimitive(PrimitiveType.Quad);
            disk.name = "Winter moon";
            disk.GetComponent<Collider>().enabled = false;
            var moon = disk.AddComponent<ArrivalMoon>();
            moon.observer = view;
            moon.surface = new Material(shader);
            var renderer = disk.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = moon.surface;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            moon.LateUpdate();
        }

        void LateUpdate()
        {
            if (!observer) return;
            var direction = new Vector3(.13f,1.32f,-1).normalized;
            float distance = observer.farClipPlane * .85f;
            transform.SetPositionAndRotation(observer.transform.position + direction * distance, Quaternion.LookRotation(direction));
            transform.localScale = Vector3.one * (.46f * distance);
        }

        void OnDestroy() { if (surface) Destroy(surface); }
    }
}
