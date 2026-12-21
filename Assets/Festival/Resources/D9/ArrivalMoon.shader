Shader "SignalZero/WinterMoon"
{
    SubShader
    {
        Tags { "Queue"="Background+10" "RenderType"="Transparent" }
        ZWrite Off Cull Off Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"
            float hash(float2 p) { return frac(sin(dot(p,float2(127.1,311.7)))*43758.54); }
            float noise(float2 p) {
                float2 q=floor(p), f=frac(p);
                f=f*f*(3-2*f);
                return lerp(lerp(hash(q),hash(q+float2(1,0)),f.x),
                            lerp(hash(q+float2(0,1)),hash(q+1),f.x),f.y);
            }
            fixed4 frag(v2f_img i):SV_Target {
                float2 uv=(i.uv-.5)*8;
                float r=length(uv);
                float disk=1-smoothstep(.975,1.01,r);
                float haze=exp(-1.35*max(0,r-1))*(1-smoothstep(3,4,r));
                float dust=noise(uv*3)*.14+noise(uv*9)*.08+noise(uv*27)*.04;
                float3 ice=float3(.91,.96,1)*(1.04-dust+.08*r);
                return fixed4(lerp(float3(.5,.72,1),ice,disk),lerp(.38*haze,1,disk));
            }
            ENDCG
        }
    }
}
