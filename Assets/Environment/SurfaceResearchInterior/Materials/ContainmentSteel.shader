Shader "HollowCreek/ContainmentSteel"
{
    Properties {
    _Atrium ("Lab reflection", Cube) = "" {}
        _Color ("Base metal", Color) = (0.3,0.27,0.24,1)
        _Metallic ("Metallic", Range(0,1)) = 0.6
        _Glossiness ("Smoothness", Range(0,1)) = 0.32
        _Stains ("Breach stains", 2D) = "black" {}
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows
        #pragma target 3.0
  #define HC_METAL
  #include "AtriumReflection.cginc"
        sampler2D _Stains;
        fixed4 _Color;
        half _Metallic, _Glossiness;
        struct Input { float3 worldPos; float3 worldNormal; };

        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            // All four steel meshes share a pivot. Project across the bent bars,
            // limiting the transfer to the torn entrance on the front side.
            float3 p = IN.worldPos - unity_ObjectToWorld._m03_m13_m23;
            float2 uv = float2(0.5 + (p.x + 0.12 * (p.z - 9.5)) * 0.1, p.y * 0.2);
            half4 stain = tex2D(_Stains, uv);
            half coverage = smoothstep(6.7, 8.4, p.z) * smoothstep(0.12, 0.8, stain.a);
            half3 dried = stain.rgb * half3(.53, .75, .66) + stain.r * half3(.0,.068,.036);
            o.Albedo = lerp(_Color.rgb, dried, coverage);
            o.Metallic = _Metallic * (1 - coverage);
            o.Smoothness = lerp(_Glossiness, 0.103, coverage);
            o.Emission = dried * coverage * 0.105 + steelLight(IN.worldPos,IN.worldNormal,saturate(1-_Metallic*1.26),coverage);
            o.Alpha = 1;
        }
        ENDCG
    }
    FallBack "Standard"
}


