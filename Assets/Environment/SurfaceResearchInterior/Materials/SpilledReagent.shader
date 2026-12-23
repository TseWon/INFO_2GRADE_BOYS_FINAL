Shader "HollowCreek/SpilledReagent" {
Properties { _Room ("Laboratory reflection", Cube) = "" {} }
SubShader {
 Tags {"Queue"="Transparent+1" "RenderType"="Transparent"}
 Pass {
 Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma target 3.0
 #include "UnityCG.cginc"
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

  float2 a=i.data.xy;
  float seed=i.data.z;
  // Slightly uneven surface and a curved meniscus around the spill.
  float edge=smoothstep(.78,1.09,length(a));
  float2 slope=float2(dust(i.world.xz*26),dust(i.world.zx*31+4))-.5;
  slope=slope*lerp(.009,.041,edge)+a*edge*.115;
  float3 ray=reflect(-view,normalize(float3(slope.x,1,slope.y)));
  float fres=pow(1-saturate(view.y),3);
  float3 tint=seed<.34?float3(.54,.27,.048):(seed<.67?float3(.25,.36,.111):float3(.37,.149,.059));
  float3 env=texCUBE(_Room,ray).rgb;
  float rim=smoothstep(.79,1.14,length(a));
  float3 c=tint*(.36+.28*dust(i.world.xz*18))+(.35+.58*fres)*env+rim*.048;
  float spec=ledReflection(i.world,ray);
  c+=float3(.72,.88,1)*(.72*spec+.115*atriumLED(i.world,ray,.065));
  half4 actor=actorReflection(i.world,ray,.32*edge);
  c=lerp(c,actor.rgb,actor.a*.86);
  return half4(c,saturate(.56+.25*actor.a+.18*rim+.33*fres+.38*spec));
 }
 ENDCG
 }
}
}


