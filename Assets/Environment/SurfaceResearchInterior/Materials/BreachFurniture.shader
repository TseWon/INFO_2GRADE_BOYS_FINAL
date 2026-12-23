Shader "HollowCreek/BreachFurniture"
{
 Properties {
    _Atrium ("Lab reflection", Cube) = "" {} _Kind ("0 desk, 1 chair, 2 rack, 3 detector", Float) = 0 }
 SubShader
 {
  Tags { "RenderType"="Opaque" "DisableBatching"="True" }
  CGPROGRAM
  #pragma surface surf Standard fullforwardshadows
  #pragma target 3.0
  #define HC_METAL
  #include "AtriumReflection.cginc"
  float _Kind;
  struct Input { float3 worldPos; float3 worldNormal; };
  float hash21(float2 p)
  {
      float3 a=frac(p.xyx*float3(.1031,.1030,.0973));
      a+=dot(a,a.yzx+33.33);
      return frac((a.x+a.y)*a.z);
  }
  float grain(float2 p)
  {
      float2 i=floor(p), f=frac(p);
      f=f*f*(3-2*f);
      return lerp(lerp(hash21(i),hash21(i+float2(1,0)),f.x),
                  lerp(hash21(i+float2(0,1)),hash21(i+1),f.x),f.y);
  }
  void surf(Input IN, inout SurfaceOutputStandard o)
  {
      float3 p=mul(unity_WorldToObject,float4(IN.worldPos,1)).xyz;
      float3 n=abs(mul(IN.worldNormal,(float3x3)unity_ObjectToWorld));
      float2 uv=n.y>max(n.x,n.z)?p.xz:(n.x>n.z?p.zy:p.xy);
      float seed=hash21(unity_ObjectToWorld._m03_m23);
      float2 q=uv+seed*7;
      float dirt=grain(q*8)*.55+grain(q*39)*.28+grain(q*223)*.17;
      float3 base=float3(.59,.54,.44);
      float3 iron=float3(.26,.235,.21);
      if(_Kind<.5)
          base=p.y>.332?float3(.46,.412,.36):(p.x>.04?iron:base);
      else if(_Kind<1.5)
          base=p.y<-.093?iron:float3(.405,.297,.214);
      else if(_Kind<2.5)
          base=p.y>.075?float3(.39,.132,.054):(p.y>.022?base:iron*1.65);
      else
          base=p.y>.052||abs(p.x)>.16?iron:float3(.69,.445,.153);
      base*=.44+dirt;
      base=lerp(base,float3(.25,.115,.055),smoothstep(.64,.84,dirt));
      if(_Kind<1.5)
      {
          // Tapered gouges with an exposed lip along one side.
          float rand=hash21(float2(seed,4.23));
          float size=(_Kind<.5?1.05:.53)*lerp(.54,1.21,rand);
          float2 center=float2((seed-.5)*(_Kind<.5?1.13:.23),
              n.y>max(n.x,n.z)?0:(_Kind<.5?-.025:.285));
          float2 a=(uv-center)/size;
          float angle=3.14*hash21(float2(seed,9.1));
          float2 axis=float2(cos(angle),sin(angle));
          float u=dot(a,axis);
          float v=dot(a,float2(-axis.y,axis.x))+(rand-.48)*u*u+.028*(dirt-.5);
          float d=1;
          for(int j=-1;j<=1;j++)
          {
              float claw=hash21(float2(seed,j+2));
              float w=saturate(1-abs(u+j*.08*rand)/(.26+.29*claw));
              d=min(d,abs(v-j*(.053+.052*seed+.044*u))-(.009+.014*claw)*w+.04*(1-step(.01,w)));
          }
          base=lerp(base,float3(.81,.69,.51),1-smoothstep(.002,.008,d));
          base=lerp(base,float3(.064,.031,.023),1-smoothstep(-.005,.002,d));
          // Dried contact smear, streaks and satellite droplets
          float r=hash21(float2(seed,11.7)+floor(n.xy+.5));
          float b=hash21(float2(seed,6.4));
          float2 hit=float2(u+.62*(r-.5),v+.46*(b-.5));
          hit.y+=hit.x*(r-.5)*.9;
          hit*=float2(.74+b,.68+1.7*r);
          float drag=grain(hit*float2(6,78));
          float radius=length(hit*float2(1.45,3.9));
          float edge=radius+.83*(.5-dirt)+.31*(.5-drag)+.19*(.5-grain(hit*9));
          float2 cell=hit*21;
          float2 id=floor(cell);
          float2 spot=frac(cell)-.2-.6*float2(hash21(id),hash21(id+4));
          float drops=step(.73,hash21(id+8))*step(length(spot),.048+.21*hash21(id+3));
          float blood=max(drops*saturate(1.45-radius),1-smoothstep(.34,.50,edge));
          float3 dry=lerp(float3(.119,.039,.025),float3(.31,.068,.036),saturate(edge*2));
          base=lerp(base,dry*(.39+dirt),blood*(.58+.42*b));
          base*=1-.52*step(d,-.002);
      }
      half3 reflected=0;
      o.Metallic=.22;
      o.Smoothness=.29-dirt*.16;
      if(_Kind>3.5)
      {
          float pits=grain(q*146);
          float oxide=smoothstep(.39,.62,dirt+.18*(pits-.5));
          float3 rust=lerp(float3(.185,.083,.045),float3(.62,.303,.119),pits);
          base=lerp(float3(.31,.293,.26)*(.58+pits),rust,oxide);
          float crust=grain(q*15)+.47*(dirt-.5)+.17*(grain(q*float2(96,16))-.5);
          float blood=smoothstep(.515,.66,crust+.12*smoothstep(.04,.15,p.y));
          base=lerp(base,float3(.217,.047,.027)*(.4+pits),blood);
          reflected=steelLight(IN.worldPos,IN.worldNormal,oxide,blood);o.Metallic=.54*(1-oxide)*(1-blood);
          o.Smoothness=.28-.16*max(oxide,blood);
      }

      o.Albedo=base;
      o.Emission=base*.115+reflected;


  }
  ENDCG
 }
 FallBack "Diffuse"
}


