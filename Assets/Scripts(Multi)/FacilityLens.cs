using UnityEngine;

namespace FacilityEscape
{
    [RequireComponent(typeof(Camera)), DisallowMultipleComponent]
    public sealed class FacilityLens : MonoBehaviour
    {
        Material lens;
        void OnEnable()
        {
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) return;
            var shader = Resources.Load<Shader>("FacilityLens");
            if (shader && shader.isSupported)
                lens = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
        }

        void OnDisable()
        {
            if (lens) Destroy(lens);
        }

        void OnRenderImage(RenderTexture source, RenderTexture destination)
        {
            if (!lens || QualitySettings.GetQualityLevel() < 2)
            {
                Graphics.Blit(source, destination);
                return;
            }
            int w = Mathf.Max(1, source.width / 4), h = Mathf.Max(1, source.height / 4);
            var bright = RenderTexture.GetTemporary(w, h, 0);
            var soft = RenderTexture.GetTemporary(w, h, 0);
            try
            {
                bright.filterMode = soft.filterMode = FilterMode.Bilinear;
                bright.wrapMode = soft.wrapMode = TextureWrapMode.Clamp;
                Graphics.Blit(source, bright, lens, 0);
                lens.SetVector("_Step", new Vector4(1f / w, 0, 0, 0));
                Graphics.Blit(bright, soft, lens, 1);
                lens.SetVector("_Step", new Vector4(0, 1f / h, 0, 0));
                Graphics.Blit(soft, bright, lens, 1);
                lens.SetTexture("_Glow", bright);
                Graphics.Blit(source, destination, lens, 2);
            }
            finally
            {
                RenderTexture.ReleaseTemporary(soft);
                RenderTexture.ReleaseTemporary(bright);
            }
        }
    }
}