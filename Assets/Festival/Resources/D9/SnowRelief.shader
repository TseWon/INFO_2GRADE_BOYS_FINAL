Shader "SignalZero/SnowRelief" {
 SubShader {
  Tags { "RenderType"="Opaque" "Queue"="Geometry+1" }
  CGPROGRAM
  #pragma surface surf Lambert vertex:vert
  struct Input { float4 shade : COLOR; };
  void vert(inout appdata_full v, out Input o){
   UNITY_INITIALIZE_OUTPUT(Input,o);
   o.shade=v.color;
  }
  void surf(Input i, inout SurfaceOutput o){
   o.Albedo=i.shade.rgb;
   o.Alpha=1;
  }
  ENDCG
 }
 Fallback "Diffuse"
}
