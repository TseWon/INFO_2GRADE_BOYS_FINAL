Shader "HollowCreek/PipeWater" {
 Properties { _Impact("Impact",Vector)=(0,0,0,0)  _Mode("Layer",Float)=0 }
 SubShader {
  Tags { "Queue"="Transparent" "RenderType"="Transparent" }
  Pass {
   Blend SrcAlpha OneMinusSrcAlpha
   ZWrite Off
   Cull Off
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   float _Mode;float4 _Impact;
   struct V {float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float3 p:TEXCOORD1; float3 n:TEXCOORD2; fixed4 col:COLOR;};
   V vert(appdata_full v){
    if(_Mode>3.5 && _Mode<4.5){
     float wave=sin(v.texcoord.y*32-_Time.y*25+v.texcoord.x*12.566);
     v.vertex.xyz+=v.normal*((.016+.024*v.texcoord.y)*wave+.014*sin(47*v.texcoord.y-_Time.y*33+v.texcoord.x*31.416));
    }
    V o;o.pos=UnityObjectToClipPos(v.vertex);o.uv=v.texcoord.xy;
    o.p=mul(unity_ObjectToWorld,v.vertex).xyz;o.n=UnityObjectToWorldNormal(v.normal);o.col=v.color;return o;
   }
   float hash(float2 p){return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453);}
   float noise(float2 p){
    float2 i=floor(p),f=frac(p);f=f*f*(3-2*f);
    return lerp(lerp(hash(i),hash(i+float2(1,0)),f.x),lerp(hash(i+float2(0,1)),hash(i+1),f.x),f.y);
   }
   fixed4 frag(V i):SV_Target {
    float t=_Time.y;
    float2 uv=i.uv*2-1;
    float a=i.col.a;
    float3 tint=float3(.27,.32,.275);
    float3 foam=float3(.61,.64,.56);
    float2 q=float2(i.p.x*42,(i.p.y+t*12)*5);
    float grit=noise(q)+.35*noise(q*2.7);
    if(_Mode>4.5){
     float fog=noise(uv*3+t*.6);
     tint=float3(.53,.65,.67);
     a*=.17*(.5+fog)*(1-smoothstep(.05,.96,dot(uv,uv)));
    }else if(_Mode>3.5){
     // Stretch the turbulent ripples along the falling streams.
     float2 flow=float2(i.uv.x*29,i.uv.y*4.5-t*6.4);
     float swell=noise(flow*.45);
     flow.x+=swell*1.6+.24*sin(flow.y*2.1);
     float f=noise(flow)+.32*noise(flow*float2(3.7,2.3));
     float edge=1-saturate(abs(dot(normalize(i.n),normalize(_WorldSpaceCameraPos-i.p))));
     float glint=smoothstep(.78,1.19,f+.09*edge);
     float lace=smoothstep(.22,.72,f+.13*swell-.17*i.uv.y);
     tint=lerp(float3(.17,.25,.265),float3(.48,.59,.57),saturate(f*.74+.16*edge));
     tint+=float3(.28,.29,.29)*glint;
     a=(.18+.38*lace+.24*glint)*(1-.39*edge*edge)*smoothstep(0,.43,i.p.y+.1*f);
    }else if(_Mode<.5){
     float rim=1-saturate(abs(dot(normalize(i.n),normalize(_WorldSpaceCameraPos-i.p))));
     tint=lerp(float3(.19,.29,.29),float3(.57,.68,.65),smoothstep(.5,1.23,grit+.14*rim));
     a*=.36+.25*grit;
    }else if(_Mode<1.5){
     float r2=dot(uv,uv);
     float spray=.57*exp2(-12*r2)+.23*exp2(-3.8*r2);
     a*=spray*smoothstep(0,.1,i.p.y)*(1-smoothstep(1.04,1.38,i.p.y));
     tint=float3(.6,.76,.79);
    }else{
     float2 d=i.p.xz-_Impact.xz;
     float dist=length(d);
     float waves=sin(dist*34-t*29+noise(d*7)*3);
     float patch=noise(d*9+t*.6);
     tint=lerp(tint*.65,foam,saturate(waves*.33+patch*.6));
     a*=(1-smoothstep(.75,1.43,dist))*(.16+.42*patch)*(_Mode>2.5?.45:1);
    }
    #ifndef UNITY_COLORSPACE_GAMMA
    tint=GammaToLinearSpace(tint);
    #endif
    return fixed4(tint,saturate(a));
   }
   ENDCG
  }
 }
}

