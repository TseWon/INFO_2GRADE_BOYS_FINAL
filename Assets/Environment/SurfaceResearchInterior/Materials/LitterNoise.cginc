float hashD(float2 p) {
 float3 a=frac(p.xyx*float3(.1031,.103,.0973));
 a+=dot(a,a.yzx+33.33);
 return frac((a.x+a.y)*a.z);
}
float dust(float2 p) {
 float2 i=floor(p),f=frac(p); f=f*f*(3-2*f);
 return lerp(lerp(hashD(i),hashD(i+float2(1,0)),f.x),lerp(hashD(i+float2(0,1)),hashD(i+1),f.x),f.y);
}
