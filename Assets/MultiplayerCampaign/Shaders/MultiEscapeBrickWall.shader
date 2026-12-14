Shader "FacilityEscape/Procedural Horror Brick"
{
    Properties
    {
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
        };

        float Hash21(float2 p)
        {
            p = frac(p * float2(123.34, 345.45));
            p += dot(p, p + 34.345);
            return frac(p.x * p.y);
        }

        float BrickCoverage(float2 uv)
        {
            float row = floor(uv.y);
            float2 cell = float2(frac(uv.x + fmod(row, 2.0) * 0.5), frac(uv.y));
            float edge = min(min(cell.x, 1.0 - cell.x), min(cell.y, 1.0 - cell.y));
            return smoothstep(_MortarWidth, _MortarWidth + 0.025, edge);
        }

        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            float3 n = normalize(IN.worldNormal);
            float2 wallUV = abs(n.x) > abs(n.z)
                ? IN.worldPos.zy * _Tiling.xy
                : IN.worldPos.xy * _Tiling.xy;
            float row = floor(wallUV.y);
            float2 cellId = float2(floor(wallUV.x + fmod(row, 2.0) * 0.5), row);
            float coverage = BrickCoverage(wallUV);
            float brickNoise = Hash21(cellId);
            float broadGrime = Hash21(floor(wallUV * float2(0.23, 0.18)));
            float dampPatch = saturate((broadGrime - 0.31) * 1.8 + _Dampness * 0.36);
            float lowerWallDamp = saturate((1.7 - IN.worldPos.y) * 0.28) * _Dampness;
            float damp = saturate(dampPatch * 0.55 + lowerWallDamp);

            float3 brick = _BrickColor.rgb * lerp(1.0 - _Variation, 1.0 + _Variation, brickNoise);
            brick *= lerp(1.0, 0.54, damp * 0.7);
            float3 mortar = _MortarColor.rgb * lerp(0.82, 1.15, broadGrime);
            o.Albedo = lerp(mortar, brick, coverage);
            o.Metallic = 0.0;
            o.Smoothness = lerp(0.06, 0.24, damp * _Dampness);
            o.Occlusion = lerp(0.82, 1.0, coverage);
            o.Alpha = 1.0;
        }
        ENDCG
    }
    FallBack "Standard"
}
