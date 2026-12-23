Shader "FacilityEscape/Procedural Horror Brick"
{
    Properties
    {
        _Weather ("Weathering", 2D) = "gray" {}
        _BrickColor ("Brick Color", Color) = (0.38, 0.12, 0.085, 1)
        _MortarColor ("Mortar Color", Color) = (0.075, 0.068, 0.06, 1)
        _Tiling ("Bricks Per Meter (Width, Height)", Vector) = (1.8, 4.2, 0, 0)
        _MortarWidth ("Mortar Width", Range(0.01, 0.16)) = 0.055
        _Dampness ("Dampness", Range(0, 1)) = 0.58
        _Variation ("Brick Variation", Range(0, 1)) = 0.24
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        LOD 250

        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows
        #pragma target 3.0

        sampler2D _Weather;
        fixed4 _BrickColor;
        fixed4 _MortarColor;
        float4 _Tiling;
        float _MortarWidth;
        float _Dampness;
        float _Variation;

        struct Input
        {
            float3 worldPos;
            float3 worldNormal;
            INTERNAL_DATA
        };

        float Hash21(float2 p)
        {
            p = frac(p * float2(123.34, 345.45));
            p += dot(p, p + 34.345);
            return frac(p.x * p.y);
        }

        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            float3 n = normalize(WorldNormalVector(IN, float3(0,0,1)));
            float2 uv = abs(n.x) > abs(n.z) ? IN.worldPos.zy : IN.worldPos.xy;
            float grit = tex2D(_Weather,uv*.58).r;
            float stains = tex2D(_Weather,uv*float2(.19,.096)+.37).r;
            float2 tile = uv * _Tiling.xy + (grit-.42)*float2(.042,.085);
            tile.x += frac(floor(tile.y)*.5);
            float variation = Hash21(floor(tile));
            float2 local = frac(tile)-.5;
            float2 dist = (.5-abs(local))*float2(2.3,1);
            float edge = min(dist.x,dist.y);
            float aa = min(.08, max(.008, max(fwidth(tile.x),fwidth(tile.y))*.42));
            float face = smoothstep(_MortarWidth-aa,_MortarWidth+.024+aa,edge);
            float bevel = smoothstep(.012,.085,edge);
            float damp = saturate((.6-stains)*1.5 + saturate(1.35-IN.worldPos.y)*.72)*_Dampness;
            float3 clay = _BrickColor.rgb * (1 + (variation*2-1)*_Variation);
            clay = lerp(clay,clay.ggg,saturate(stains*.55));
            o.Albedo = lerp(_MortarColor.rgb,clay,face) * (.56+grit*1.28) * (1-.43*damp);
            o.Albedo *= .76+.24*bevel;
            float2 slope = sign(local) * (1-smoothstep(.015,.08,dist)) * face;
            float3 world = normalize(n + float3(abs(n.x)>.5 ? 0 : slope.x,slope.y,abs(n.x)>.5 ? slope.x : 0)*.48);
            o.Normal = normalize(float3(dot(world,WorldNormalVector(IN,float3(1,0,0))),
                dot(world,WorldNormalVector(IN,float3(0,1,0))),dot(world,n)));
            o.Metallic = 0;
            o.Smoothness = .07 + damp*.34;
            o.Occlusion = lerp(.58,1,bevel);
            o.Alpha = 1;
        }
        ENDCG
    }
    FallBack "Standard"
}
