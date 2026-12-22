Shader "HollowCreek/StorageDust" {
 SubShader {
  Tags { "Queue"="Transparent" "RenderType"="Transparent" }
  Blend SrcAlpha OneMinusSrcAlpha
  Cull Off ZWrite Off
  Pass {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   struct Varyings { float4 pos:SV_POSITION; half4 tint:COLOR; float2 uv:TEXCOORD0; };
   Varyings vert(appdata_full v) {
    Varyings o;
    o.pos = UnityObjectToClipPos(v.vertex);
    o.tint = v.color;
    o.tint.a *= smoothstep(.35, 2.1, -UnityObjectToViewPos(v.vertex).z);
    o.uv = v.texcoord.xy * 2 - 1;
    return o;
   }
   half4 frag(Varyings i):SV_Target {
    half falloff = saturate(1 - dot(i.uv,i.uv));
    return half4(i.tint.rgb, i.tint.a * falloff * falloff);
   }
   ENDCG
  }
 }
}
