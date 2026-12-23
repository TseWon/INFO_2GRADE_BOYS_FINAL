Shader "Hidden/SoloActorCapture" {
 SubShader {
  Pass {
   Cull Off ZTest LEqual ZWrite On
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma target 3.5
   #pragma multi_compile_local _ WINDOW_SOLDIER
   #include "UnityCG.cginc"
   float4x4 _Pose[48];
   float4 _Across, _Upward, _Forward, _Origin;
   sampler2D _Skin;
   sampler2D _Carbine;
   struct V {float4 pos:SV_POSITION; float2 uv:TEXCOORD0;
    #ifdef WINDOW_SOLDIER
     half3 normal:TEXCOORD1;
     half4 finish:COLOR;
    #endif
   };
   V vert(float4 pos:POSITION,float2 uv:TEXCOORD0,float4 idx:TEXCOORD1,float4 w:TEXCOORD2
    #ifdef WINDOW_SOLDIER
     ,float3 normal:NORMAL,half4 finish:COLOR
    #endif
   ){
    int4 b=int4(idx);
    float3 p=(mul(_Pose[b.x],pos)*w.x+mul(_Pose[b.y],pos)*w.y+
              mul(_Pose[b.z],pos)*w.z+mul(_Pose[b.w],pos)*w.w).xyz-_Origin.xyz;
    V o;
    #ifdef WINDOW_SOLDIER
     o.normal=normalize(mul((float3x3)_Pose[b.x],normal)*w.x+mul((float3x3)_Pose[b.y],normal)*w.y+
                        mul((float3x3)_Pose[b.z],normal)*w.z+mul((float3x3)_Pose[b.w],normal)*w.w);
     o.finish=finish;
    #endif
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
    #ifdef WINDOW_SOLDIER
     half3 n=normalize(i.normal);
     half3 toEye=-_Forward.xyz;
     half3 light=normalize(half3(-.41,.86,.27)+toEye*.48);
     half wrap=saturate(.27+.73*dot(n,light));
     half rim=1-saturate(dot(n,toEye));
     half3 baseColor=tex2D(_Skin,i.uv).rgb;
     if(i.finish.a>.9) baseColor=tex2D(_Carbine,i.uv).rgb;
     else if(i.finish.a>.1) baseColor=i.finish.rgb;
     half3 c=baseColor*(.26+wrap*.84)+half3(.009,.014,.018)+.054*rim*rim;
     if(i.finish.a>.3 && i.finish.a<.5){
       half3 ray=reflect(-toEye,n);
       half band=saturate(1-abs(ray.y-.38+ray.x*.23)*12);
       c=half3(.024,.046,.055)+half3(.13,.22,.27)*saturate(ray.y+.31)+.36*band+rim*.22;
     } else if(i.finish.a>.5 && i.finish.a<.7){
       c+=.37*pow(saturate(dot(n,normalize(toEye+light))),22);
     } else if(i.finish.a>.7 && i.finish.a<.9){
       c*=.92+.08*cos(i.uv.y*68);
     }
     return half4(c,1);
    #else
    half3 c=tex2D(_Skin,i.uv).rgb;
    return half4(c*.64+half3(.029,.033,.038),1);
    #endif
   }
   ENDCG
  }
 }
}
