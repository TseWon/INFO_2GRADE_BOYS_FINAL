Shader "SignalZero/TitleReveal"
{
    Properties { _MainTex ("Preview", 2D) = "white" {} _Fade ("Fade", Float) = 0 _Multi ("Multi", Float) = 0 }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float _Fade, _Multi;
            fixed4 frag(v2f_img i) : SV_Target
            {
                // Coordinates in the same 1751 x 898 layout as the button hit boxes.
                float2 p = float2(i.uv.x,1-i.uv.y)*float2(1751,898);
                float2 uv = i.uv;
                uv.y = lerp(.010 + uv.y*.978, uv.y, _Multi);
                fixed3 rgb = tex2D(_MainTex,uv).rgb;
                float solo = smoothstep(565,745,p.x)*(1-smoothstep(985,1160,p.x))
                           * smoothstep(343,412,p.y)*(1-smoothstep(612,772,p.y));
                // Keep the head visible beside the title and widen towards the feet.
                float shoulder = smoothstep(326,430,p.y);
                float left = lerp(940,640,shoulder);
                float multi = smoothstep(left,left+175-110*(1-shoulder),p.x)
                            * (1-smoothstep(1210,1380,p.x))*smoothstep(162,255,p.y);
                multi *= 1-smoothstep(1190,1270,p.x)*smoothstep(724,800,p.y);
                return fixed4(rgb,lerp(solo,multi,_Multi)*_Fade);
            }
            ENDCG
        }
    }
}
