Shader "HollowCreek/LabTileWorld" {
 Properties {
  _MainTex ("Resin", 2D) = "white" {}
  _Color ("Tint", Color) = (1,1,1,1)
 }
 SubShader {
  Tags { "RenderType"="Opaque" }
  CGPROGRAM
  #pragma surface surf Standard fullforwardshadows
  sampler2D _MainTex;
  fixed4 _Color;
  struct Input { float3 worldPos; };
  float grain(float2 p) {
   float2 i=floor(p),f=frac(p);
   f=f*f*(3-2*f);
   float4 n=dot(i,float2(1,57))+float4(0,1,57,58);
   float4 h=frac(sin(n)*43758.54);
   return lerp(lerp(h.x,h.y,f.x),lerp(h.z,h.w,f.x),f.y);
  }
  void surf(Input IN, inout SurfaceOutputStandard o) {
   o.Albedo = tex2D(_MainTex, IN.worldPos.xz / 3.0).rgb * _Color.rgb;
   float2 p=IN.worldPos.xz;
   float grit=grain(p*60);
   float stain=grain(p*.9)*.53+grain(p*4)*.25+grain(p*17)*.14+grit*.08;
   float rust=smoothstep(.57,.71,stain);
   float2 cell=frac(p*2)-.5;
   float split=abs(cell.y-cell.x*.7+.19*(grain(p*18)-.5));
   float crack=(1-smoothstep(.002,.017,split))*smoothstep(.47,.62,stain);
   float chip=smoothstep(.4,.5,max(abs(cell.x),abs(cell.y)))*smoothstep(.58,.72,stain+grit*.08);
   o.Albedo=lerp(o.Albedo,lerp(float3(.048,.013,.006),float3(.27,.071,.017),grit),rust);
   o.Albedo*=1-.87*max(crack,chip);
   o.Smoothness = lerp(.16,.025,rust);
  }
  ENDCG
 }
 Fallback "Standard"
}
