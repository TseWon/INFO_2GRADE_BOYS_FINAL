Shader "Hidden/SoloActorCapture" {
 SubShader {
  Pass {
   Cull Off ZTest LEqual ZWrite On
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma target 3.5
   #include "UnityCG.cginc"
   float4x4 _Pose[48];
   float4 _Across, _Upward, _Forward, _Origin;
   sampler2D _Skin;
   struct V {float4 pos:SV_POSITION; float2 uv:TEXCOORD0;};
   V vert(float4 pos:POSITION,float2 uv:TEXCOORD0,float4 idx:TEXCOORD1,float4 w:TEXCOORD2){
    int4 b=int4(idx);
    float3 p=(mul(_Pose[b.x],pos)*w.x+mul(_Pose[b.y],pos)*w.y+
              mul(_Pose[b.z],pos)*w.z+mul(_Pose[b.w],pos)*w.w).xyz-_Origin.xyz;
    V o;
    float depth=.5+dot(p,_Forward.xyz)*.12;
    #if defined(UNITY_REVERSED_Z)
     depth=1-depth;
    #endif
    o.pos=float4(dot(_Across.xyz,p),dot(_Upward.xyz,p),depth,1);
    #if UNITY_UV_STARTS_AT_TOP
     o.pos.y=-o.pos.y;
    #endif
    o.uv=uv;
    return o;
   }
   half4 frag(V i):SV_Target {
    half3 c=tex2D(_Skin,i.uv).rgb;
    return half4(c*.64+half3(.029,.033,.038),1);
   }
   ENDCG
  }
 }
}
