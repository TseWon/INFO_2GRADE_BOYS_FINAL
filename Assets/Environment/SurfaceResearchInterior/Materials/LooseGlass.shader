Shader "HollowCreek/LooseGlass" {
Properties { _Room ("Laboratory reflection", Cube) = "" {} }
SubShader {
 Tags {"Queue"="Transparent+4" "RenderType"="Transparent"}
 Pass {
 Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma target 3.0
 #include "UnityCG.cginc"
 #define HC_AGED_GLASS
 #include "LitterNoise.cginc"
 samplerCUBE _Room;
 struct V {float4 pos:SV_POSITION;float3 world:TEXCOORD0;float3 n:TEXCOORD1;float4 data:TEXCOORD2;};
 V vert(appdata_full v){
  V o;o.pos=UnityObjectToClipPos(v.vertex);o.world=mul(unity_ObjectToWorld,v.vertex).xyz;
  o.n=UnityObjectToWorldNormal(v.normal);o.data=float4(v.texcoord.xy,v.texcoord1.xy);return o;
 }
#include "AtriumReflection.cginc"
 half4 frag(V i):SV_Target {
  float3 view=normalize(_WorldSpaceCameraPos-i.world);
  float3 n=normalize(i.n);
  float fres=pow(1-saturate(abs(dot(view,n))),3);
  float3 env=texCUBE(_Room,reflect(-view,n)).rgb;
  float brightness=dot(env,float3(.299,.587,.114));
  float2 uv=i.data.xy+frac(i.data.z)*11;
  float edge=i.data.w;
  float dirt=dust(uv*16);
  half3 glass=lerp(env,brightness.xxx,.79)*1.23+float3(.041,.053,.045)+.026*dirt;
  glass+=edge*(.104+.165*brightness);
  half alpha=saturate(.215+.54*fres+.48*edge+.29*brightness+.09*dirt);
  float2 a=i.data.xy+float2(frac(i.data.z)-.6,.28);
  float dry=length(a*float2(.85,1.36))+.48*(.5-dust(uv*4))+.26*(.5-dirt);
  float blood=step(2,i.data.z)*max(1-smoothstep(.37,.56,dry),smoothstep(.85,.94,dirt));
  float spec=ledReflection(i.world,reflect(-view,n));
  glass+=float3(.72,.88,1)*spec*1.38;
  alpha=saturate(alpha+spec*.58);
  half3 wear=glassWear(i.world.xz*3.5,edge,dirt);
  half4 actor=actorReflection(i.world,reflect(-view,n),.53*wear.x+.63*wear.y);
  glass=lerp(glass,actor.rgb,actor.a*.93);
  alpha=lerp(alpha,.87,actor.a);
  ageGlass(glass,alpha,wear);
  return half4(lerp(glass,float3(.158,.038,.021)*(.54+dirt),blood),lerp(alpha,.94,blood));
 }
 ENDCG
 }
}
}


