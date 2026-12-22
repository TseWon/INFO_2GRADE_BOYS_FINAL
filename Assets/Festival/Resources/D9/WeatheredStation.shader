Shader "SignalZero/WeatheredStation"
{
 Properties {
  _Iron("Perimeter",Float)=0
  _Glass("Glass",Float)=0
  _Color("Tint",Color)=(1,1,1,1)
  _MainTex("Base color",2D)="white"{}
  _BumpMap("Normal",2D)="bump"{}
  _BumpScale("Normal strength",Range(0,1))=.28
  _MetallicGlossMap("Metallic R / Smoothness A",2D)="white"{}
  _SnowAmount("Snow coverage",Range(0,1))=.65
  _SnowColor("Snow tint",Color)=(.78,.83,.87,1)
 }
 SubShader {
  Tags {"RenderType"="Opaque"} LOD 300
  CGPROGRAM
  #pragma surface surf Standard fullforwardshadows addshadow
  #pragma target 3.0
  #include "UnityStandardUtils.cginc"
  sampler2D _MainTex,_BumpMap,_MetallicGlossMap;
  fixed4 _Color,_SnowColor;half _Iron,_Glass;half _BumpScale,_SnowAmount;
  struct Input {float2 uv_MainTex;float2 uv_BumpMap;float3 worldPos;float3 worldNormal;INTERNAL_DATA};
  float hash(float2 p){return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453);}
  float grain(float2 p){float2 i=floor(p),f=frac(p);f=f*f*(3-2*f);return lerp(lerp(hash(i),hash(i+float2(1,0)),f.x),lerp(hash(i+float2(0,1)),hash(i+1),f.x),f.y);}
  void surf(Input IN,inout SurfaceOutputStandard o){
   fixed3 base=tex2D(_MainTex,IN.uv_MainTex).rgb*_Color.rgb;
   fixed4 surface=tex2D(_MetallicGlossMap,IN.uv_MainTex);
   float3 normal=UnpackScaleNormal(tex2D(_BumpMap,IN.uv_BumpMap),_BumpScale);
   float up=WorldNormalVector(IN,float3(0,0,1)).y;
   float breakup=grain(IN.worldPos.xz*2.4)*.2+grain(IN.worldPos.xz*.23)*.15;
   float snow=smoothstep(.35,.82,up+breakup-.15)*_SnowAmount;
   float3 p=IN.worldPos;
   if(_Iron>.5){
    p=mul(unity_WorldToObject,float4(p,1)).xyz*120;
    p=p.xzy;
    surface.ra=float2(.65,.32);
    snow=0;
   }
   float2 q=float2(p.x+p.z*.82,p.y+p.z*.09);
   float grit=grain(q*91);
   float patchiness=grain(q*2.8)*.45+grain(q*13)*.23+grit*.16;
   float streak=grain(q*float2(28,1.6))*.21;
   float decay=patchiness+streak+.14*saturate(2-IN.worldPos.y);
   float rust=smoothstep(.595,.76,decay+.13*_Iron);
   float3 oxide=lerp(float3(.075,.023,.009),float3(.48,.163,.042),grit);
   if(_Glass>.5){
    // Hairline cracks radiating from the fractured rims.
    float2 v=p.xy-float2(-2.39,5.095);
    if(p.x>0)v=p.xy-float2(1.55,5.365);
    if(abs(p.x)>7)v=float2(abs(p.x)-9,p.y-2.695);
    float r=length(v);
    float spoke=abs(sin(atan2(v.y,v.x)*6+r*1.7+grain(v*19)*.5));
    float crack=(1-smoothstep(.012,.056,spoke))*(1-smoothstep(.28,.65,r));
    base=lerp(base,float3(.43,.55,.58),crack);
    rust=0;
   }else{
    base=lerp(base*(.74+.18*grit),oxide,rust);
    surface.ra=lerp(surface.ra,float2(.025,.14),rust);
    normal.xy+=(grit-.5)*rust*.33;
   }
   if(_Iron<.5 && _Glass<.5 && p.z<-60.86 && abs(p.x)>1.95 && p.y<2.4){
    float2 v=p.xy-float2(p.x<0?-2.86:3.21,p.x<0?1.69:1.42);
    v.y+=v.x*.23;
    float edge=grain(v*19)*.35+grit*.18;
    float smear=1-smoothstep(.55,1.05,length(v*float2(1.85,5.2))+edge-.25);
    float drip=smoothstep(.66,.83,grain(float2(v.x*58,1)))*saturate(1-abs(v.x)*2.6)
      *smoothstep(-.76,-.14,v.y)*(1-smoothstep(-.1,.05,v.y));
    float stain=saturate(smear+drip*2);
    base=lerp(base,float3(.185,.013,.007)*(.6+grit),stain);
    surface.ra=lerp(surface.ra,float2(0,.09),stain);
   }
   o.Albedo=lerp(base,_SnowColor.rgb*(.95+.05*grain(IN.worldPos.xz*14)),snow);
   if(_Iron<.5 && _Glass<.5 && p.z>-61.13 && p.z<-61.04 && abs(p.x)<5.34 && p.y>4.6 && p.y<5.69){
    o.Albedo*=.08;
    surface.ra=float2(0,.04);
   }
   o.Normal=normalize(lerp(normal,float3(0,0,1),snow*.85));
   o.Metallic=lerp(surface.r,0,snow);o.Smoothness=lerp(surface.a,.16,snow);o.Alpha=1;
   if(_SnowAmount==0 && _Iron==0 && _Glass==0){o.Metallic=.08;o.Smoothness=.13;o.Albedo*=.72;}
  }
  ENDCG
 }
 FallBack "Standard"
}

