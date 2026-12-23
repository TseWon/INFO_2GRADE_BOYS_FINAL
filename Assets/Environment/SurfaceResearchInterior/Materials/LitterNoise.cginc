float hashD(float2 p) {
 float3 a=frac(p.xyx*float3(.1031,.103,.0973));
 a+=dot(a,a.yzx+33.33);
 return frac((a.x+a.y)*a.z);
}
float dust(float2 p) {
 float2 i=floor(p),f=frac(p); f=f*f*(3-2*f);
 return lerp(lerp(hashD(i),hashD(i+float2(1,0)),f.x),lerp(hashD(i+float2(0,1)),hashD(i+1),f.x),f.y);
}
#ifdef HC_AGED_GLASS
// Mineral film, cloudy etching and dark patches of lost silvering.
half3 glassWear(float2 p,half edge,half grain) {
 half field=dust(p*2.7)+.24*(dust(p*float2(21,6))-.5)+.13*(grain-.5)+.19*edge;
 half fog=smoothstep(.39,.94,field);
 half scale=smoothstep(.69,.91,field+.12*grain);
 half pits=smoothstep(.96,1.09,field+.29*(grain-.4));
 return half3(fog,scale,pits);
}
void ageGlass(inout half3 c,inout half opacity,half3 wear) {
 c=lerp(c,half3(.36,.419,.403),.16*wear.x+.36*wear.y);
 c=lerp(c,half3(.087,.057,.036),.84*wear.z);
 opacity=lerp(opacity,.84,.13*wear.x+.29*wear.y+.63*wear.z*(1-.12*wear.y));
}
#endif
