Shader "HollowCreek/LabRemnants" {
Properties {
    _Atrium ("Lab reflection", Cube) = "" {}
 [HideInInspector] _MainTex ("UV",2D)="white" {}
 _Color ("Tint",Color)=(1,1,1,1)
 _Kind ("0 paper, 1 steel, 2 rubber, 3 vial, 4 coating, 5 label",Float)=0
}
SubShader {
 Tags {"RenderType"="Opaque"}
 Cull Off
 CGPROGRAM
 #pragma surface surf Standard fullforwardshadows
 #pragma target 3.0
  #define HC_METAL
  #include "AtriumReflection.cginc"
 #include "LitterNoise.cginc"
 float4 _Color;
 float _Kind;
 struct Input {float3 worldPos;float3 worldNormal;float2 uv_MainTex;};
 void surf(Input i,inout SurfaceOutputStandard o) {
  float3 p=i.worldPos;
  float2 q=p.xz+p.y*float2(.713,.512);
  float grit=dust(q*390);
  float wear=.52*dust(q*14)+.28*dust(q*86)+.2*grit;
  float3 c=_Color.rgb*(.62+.62*wear);
  half3 reflected=0;
  o.Metallic=.07;o.Smoothness=.24;
  if(_Kind<.5 || _Kind>4.5) {
   float2 a=i.uv_MainTex;
   float sheet=floor(a.x);a.x=frac(a.x);
   float fiber=dust(q*float2(730,175));
   c*=.74+.18*grit+.26*fiber;
   if(_Kind<.5) {
    float e=min(min(a.x,1-a.x),min(a.y,1-a.y));
    c*=.7+.3*smoothstep(0,.038,e+.02*(grit-.5));
    float seed=hashD(sheet.xx);
    float layout=fmod(sheet,4);
    float rows=21+floor(seed*19);
    float row=floor(a.y*rows);
    float band=step(.12,a.y)*step(a.y,.8)*step(.08,a.x)*step(a.x,.92);
    float ink=step(frac(a.y*rows),.3)*step(a.x,.45+.48*hashD(float2(sheet,row)))*step(.23,hashD(float2(floor(a.x*74),row+sheet)));
    float grid=max(step(frac(a.y*16),.038),step(frac(a.x*8),.023));
    float graph=abs(a.y-.54-.07*sin(a.x*15+seed)-.16*sin(a.x*38)*pow(abs(sin(a.x*18)),8));
    if(layout<.5) ink=max(.65*grid,ink*.76);
    else if(layout<1.5 && a.y>.34) ink=max(grid*.21,1-smoothstep(.004,.013,graph));
    else if(layout<2.5 && a.x>.46 && a.x<.53) ink=0;
    else if(layout>2.5 && row<rows*.39) ink=0;
    float heading=step(.09,a.x)*step(a.x,.36+.48*seed)*step(.85,a.y)*step(a.y,.9);
    c*=1-.72*(ink*band+heading);
    c*=.78+.27*seed;
    float wrinkle=abs(sin(15*a.x+10*a.y+sheet));
    c*=.87+.13*smoothstep(0,.25,wrinkle);
    c=lerp(c,float3(.34,.195,.098),.58*smoothstep(.58,.82,wear));
    float2 offset=a-float2(.18+.64*seed,.25+.55*hashD(sheet.xx+5));
    float dist=length(offset*float2(1.1,1.65))+.16*(.5-dust(q*65))+.10*(.5-grit);
    float spots=step(.84,dust(q*140))*step(dist,.48);
    float stain=step(fmod(sheet,3),1.1)*max(spots,1-smoothstep(.115,.211,dist));
    c=lerp(c,float3(.235,.053,.029)*(.46+wear),stain*.96);
   }
   o.Metallic=0;o.Smoothness=.095;
  } else if(_Kind<1.5) {
   float corrosion=smoothstep(.525,.71,wear);
   c=lerp(c*(.82+.37*grit),float3(.35,.147,.057)*(.48+grit),corrosion);
   reflected=steelLight(i.worldPos,i.worldNormal,corrosion,0);o.Metallic=.68-.57*corrosion;o.Smoothness=.52-.41*corrosion;
  } else if(_Kind<2.5) {c*=.69+.46*grit;o.Smoothness=.135;}
  else if(_Kind<3.5) {
   float f=pow(1-saturate(abs(dot(normalize(i.worldNormal),normalize(_WorldSpaceCameraPos-p)))),3);
   c+=f*.25;o.Smoothness=.88;o.Metallic=.23;
  } else {
   c=lerp(c,float3(.205,.174,.138),smoothstep(.635,.81,wear));o.Smoothness=.37;
  }
  o.Albedo=c;o.Emission=c*.105+reflected;
 }
 ENDCG
}
FallBack "Standard"
}

