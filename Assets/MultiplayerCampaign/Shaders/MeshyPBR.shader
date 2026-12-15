Shader "MultiScene/MeshyPBR"
{
    Properties
    {
        _MainTex ("Base Color", 2D) = "white" {}
        _BumpMap ("Tangent Space Normal", 2D) = "bump" {}
        _ORM ("Metallic (B), Roughness (G)", 2D) = "white" {}
        _NormalScale ("Normal Strength", Range(0, 2)) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        LOD 300

        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows
        #pragma target 3.0

        sampler2D _MainTex;
        sampler2D _BumpMap;
        sampler2D _ORM;
        half _NormalScale;

        struct Input
        {
            float2 uv_MainTex;
        };

        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            fixed4 baseColor = tex2D(_MainTex, IN.uv_MainTex);
            fixed4 orm = tex2D(_ORM, IN.uv_MainTex);
            float3 normalTS = UnpackNormal(tex2D(_BumpMap, IN.uv_MainTex));
            normalTS.xy *= _NormalScale;

            o.Albedo = baseColor.rgb;
            o.Normal = normalize(normalTS);
            o.Metallic = saturate(orm.b);
            o.Smoothness = saturate(1.0h - orm.g);
            o.Alpha = baseColor.a;
        }
        ENDCG
    }
    FallBack "Standard"
}
