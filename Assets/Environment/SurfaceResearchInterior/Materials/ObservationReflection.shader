Shader "HollowCreek/ObservationReflection"
{
 Properties {
    _Color ("Glass tint",Color)=(.64,.77,.82,.08)
    _Room ("Laboratory", Cube)="" {}
 }
 SubShader {
  Tags { "Queue"="Transparent" "RenderType"="Transparent" }
  Pass {
   // The remaining panes have opposing triangles. Draw only the face toward the viewer.
   Cull Back ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma target 3.5
   #include "UnityCG.cginc"
   samplerCUBE _Room;
   sampler2D _PaneActors;
   float4 _SoloCenters[2];
   float3 _PaneAcross, _PaneUp;
   float _PaneCount;
   half4 _Color;
   struct V { float4 pos:SV_POSITION; float3 p:TEXCOORD0; float3 n:TEXCOORD1; };
   V vert(appdata_base v) {
     V o;
     o.pos=UnityObjectToClipPos(v.vertex);
     o.p=mul(unity_ObjectToWorld,v.vertex).xyz;
     o.n=UnityObjectToWorldNormal(v.normal);
     return o;
   }
   half4 frag(V i):SV_Target {
     float3 toEye=_WorldSpaceCameraPos-i.p;
     float eyeDistance=max(.001,length(toEye));
     float3 view=toEye/eyeDistance;
     float3 n=normalize(i.n);
     float3 ray=reflect(-view,n);
     float facing=abs(dot(n,view));
     half fres=pow(1-saturate(facing),4);
     half3 room=texCUBE(_Room,ray).rgb;
     half3 col=room*.63+_Color.rgb*.24;
     half alpha=min(.58h,_Color.a)+.18*fres;
     float3 axis=cross(_PaneAcross,_PaneUp);
     float denom=dot(ray,axis);
     float nearest=17;
     half4 actor=0;
     // Projection is limited to the camera side of each surviving piece of glass.
     [branch] if (_PaneCount>.5 && denom>.07) {
       float inv=rcp(denom);
       [loop] for(int k=0;k<_PaneCount;k++){
         float3 d=_SoloCenters[k].xyz-i.p;
         float t=dot(d,axis)*inv;
         if(t<=0 || t>=nearest || dot(d,n)*dot(view,n)<0) continue;
         float3 q=(ray*t-d)*_SoloCenters[k].w;
         float2 uv=float2(dot(q,_PaneAcross),dot(q,_PaneUp));
         if(max(abs(uv.x),abs(uv.y))>.987) continue;
         uv=uv*.5+.5;
         uv.x=(uv.x+k)*.5;
         // Virtual image distance includes both sides of the reflection path.
         float path=eyeDistance+t;
         float lod=clamp(log2(max(1.0,(path-2.5)*.51)),0,2.75);
         float pad=exp2(lod)*(.65/1024.0);
         uv.x=clamp(uv.x,k*.5+pad,(k+1)*.5-pad);
         half4 sampleActor=tex2Dlod(_PaneActors,float4(uv,0,lod));
         if(sampleActor.a>.01){
           // Transparent texels contribute black to the mip chain.
           actor=half4(sampleActor.rgb/max(sampleActor.a,.08),sampleActor.a);
           nearest=t;
         }
       }
     }
     float visibility=actor.a*(1-smoothstep(13,17,nearest));
     col=lerp(col,actor.rgb*1.09+room*.115,visibility);
     float closeUp=1-smoothstep(3,10,eyeDistance+nearest);
     alpha=lerp(alpha,.55+.14*closeUp+.15*fres,visibility);
     return half4(col,alpha);
   }
   ENDCG
  }
 }
 FallBack "Transparent/Diffuse"
}
