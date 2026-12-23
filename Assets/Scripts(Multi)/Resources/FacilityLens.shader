Shader "Hidden/FacilityEscape/Lens"
{
    Properties { _MainTex ("Source", 2D) = "white" {} }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        CGINCLUDE
        #include "UnityCG.cginc"
        sampler2D _MainTex, _Glow;
        float4 _MainTex_TexelSize;
        float2 _Step;

        half3 highlight(float2 uv)
        {
            half3 c = tex2D(_MainTex,uv).rgb;
            return min(c,1.6) * smoothstep(.65,1.15,max(c.r,max(c.g,c.b)));
        }

        half4 extractLight(v2f_img i) : SV_Target
        {
            float2 d = abs(_MainTex_TexelSize.xy);
            float2 e = d * float2(1,-1);
            return half4((highlight(i.uv+d)+highlight(i.uv-d)+highlight(i.uv+e)+highlight(i.uv-e))*.25,1);
        }

        half4 blurLight(v2f_img i) : SV_Target
        {
            float2 a = _Step * 1.407, b = _Step * 3.294;
            return tex2D(_MainTex,i.uv)*.204 +
                (tex2D(_MainTex,i.uv+a)+tex2D(_MainTex,i.uv-a))*.304 +
                (tex2D(_MainTex,i.uv+b)+tex2D(_MainTex,i.uv-b))*.094;
        }

        half4 finishImage(v2f_img i) : SV_Target
        {
            half4 raw = tex2D(_MainTex,i.uv);
            half3 c = max(0,raw.rgb);
            // Neutral luminance adjustment keeps the monochrome chair view monochrome.
            half y = saturate(dot(c,half3(.213,.715,.072)));
            c *= 1.0 + .13 * (1-y) + .12 * (y-.45);
            c += min(.022, y*.27) * (1-smoothstep(.14,.42,y));
            c = min(c,.78) + .22 * (1 - rcp(1 + max(0,c-.78)*5.4));
            float2 edge = (i.uv-.5)*2;
            c *= 1-.15*smoothstep(.38,1.85,dot(edge,edge));
            c += tex2D(_Glow,i.uv).rgb * .36;
            return half4(c,raw.a);
        }
        ENDCG
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment extractLight
            ENDCG
        }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment blurLight
            ENDCG
        }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment finishImage
            ENDCG
        }
    }
    Fallback Off
}