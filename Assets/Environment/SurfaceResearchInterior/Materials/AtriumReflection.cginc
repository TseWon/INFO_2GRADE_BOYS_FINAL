#ifndef HC_ATRIUM_REFLECTION
#define HC_ATRIUM_REFLECTION
// Reflected ray intersects the two long rows and two pairs of side diffusers.
float lamp(float2 hit,float2 center,float2 halfSize,float spread) {
 float2 d=max(abs(hit-center)-halfSize,0);
 float d2=dot(d,d);
 return .88*exp2(-d2/(spread*spread))+.13*exp2(-d2/(14*spread*spread));
}
float atriumLED(float3 origin,float3 ray,float blur) {
 if(ray.y<=.055 || origin.y>=4.08) return 0;
 float travel=(4.08-origin.y)/ray.y;
 float2 hit=origin.xz+travel*ray.xz;
 float x=clamp(round(hit.x/7),-2,2)*7;
 float side=hit.x<0?-14:14;
 float s=.052+(.013+blur)*travel;
 return (lamp(hit,float2(x,17),float2(.17,.76),s)+lamp(hit,float2(x,-19),float2(.76,.17),s)
       +lamp(hit,float2(side,-7),float2(.17,.76),s)+lamp(hit,float2(side,5),float2(.76,.17),s))*saturate(1.36-travel*.046);
}
float ledReflection(float3 p,float3 ray) {return atriumLED(p,ray,0);}
sampler2D _SoloActors;
float4 _SoloCenters[2],_SoloAxes[2],_SoloUps[2];
float _SoloCount;
// Intersect the reflected ray with each live, camera-oriented character image.
half4 actorReflection(float3 p,float3 ray,float roughness) {
 half4 result=0;
 float best=9;
 [loop] for(int i=0;i<_SoloCount;i++){
  float3 d=_SoloCenters[i].xyz-p;
  if(dot(d,d)>81) continue;
  float3 x=_SoloAxes[i].xyz,y=_SoloUps[i].xyz;
  float3 axis=cross(x,y);
  float denom=dot(axis,ray);
  if(abs(denom)<.0001) continue;
  float t=dot(d,axis)/denom;
  if(t<=0 || t>=best) continue;
  float3 q=t*ray-d;
  float2 uv=float2(dot(q,x),dot(q,y));
  if(max(abs(uv.x),abs(uv.y))>.989) continue;
  uv=uv*.5+.5;
  uv.x=(uv.x+i)*.5;
  // Optical path to the virtual image. Keep both trilinear taps inside this actor's tile.
  float path=distance(_WorldSpaceCameraPos,p)+t;
  float lod=clamp(log2(max(1.0,(path-2.5)*.51))+roughness,0,3.5);
  float pad=exp2(ceil(lod))*(.51/512.0);
  uv.x=clamp(uv.x,i*.5+pad,(i+1)*.5-pad);
  half4 a=tex2Dlod(_SoloActors,float4(uv,0,lod));
  if(a.a>.02) {
   best=t;
   result=half4(a.rgb/max(a.a,.08),a.a*(1-smoothstep(6,9,t)));
  }
 }
 return result;
}
#ifdef HC_METAL
samplerCUBE _Atrium;
half3 steelLight(float3 p,float3 normal,float rust,float stain) {
 float3 v=normalize(_WorldSpaceCameraPos-p);
 float3 n=normalize(normal);
 float3 ray=reflect(-v,n);
 float grazing=pow(1-saturate(abs(dot(v,n))),3);
 float3 env=texCUBElod(_Atrium,float4(ray,2.1+rust*3)).rgb;
 float led=atriumLED(p,ray,.046+.18*rust);
 float3 shine=env*(.26+.39*grazing)+float3(.72,.88,1)*led*.71;
 half4 actor=actorReflection(p,ray,.1+rust*1.15);
 shine=lerp(shine,actor.rgb*.84,actor.a);
 return shine*lerp(float3(1,1,1),float3(.16,.105,.068),rust)*(1-.95*stain);
}
#endif
#endif

