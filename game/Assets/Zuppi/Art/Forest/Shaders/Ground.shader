Shader "Zuppi/Ground"
{
    Properties
    {
        _Grass ("Grass", 2D) = "white" {}
        _Path ("Path", 2D) = "white" {}
        _Trail ("Where the path runs", 2D) = "black" {}
        _Area ("Map area: x, z, width, depth", Vector) = (-33, -24, 66, 64)
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog
            #include "Forest.hlsl"
            TEXTURE2D(_Grass); SAMPLER(sampler_Grass);
            TEXTURE2D(_Path); SAMPLER(sampler_Path);
            TEXTURE2D(_Trail); SAMPLER(sampler_Trail);
            CBUFFER_START(UnityPerMaterial)
                float4 _Grass_ST, _Path_ST, _Trail_ST, _Area;
            CBUFFER_END
            struct Point { float4 clip : SV_POSITION; float3 world : TEXCOORD0; half3 normal : TEXCOORD1; half fog : TEXCOORD2; };
            Point Vert(float3 position : POSITION, float3 normal : NORMAL)
            {
                Point o;
                o.world = TransformObjectToWorld(position);
                o.clip = TransformWorldToHClip(o.world);
                o.normal = TransformObjectToWorldNormal(normal);
                o.fog = ComputeFogFactor(o.clip.z);
                return o;
            }
            half4 Frag(Point i) : SV_Target
            {
                float2 p = i.world.xz;
                half broad = Noise(p * 0.45), fine = Noise(p * 3.1), grit = Noise(p * 9);
                half trail = SAMPLE_TEXTURE2D(_Trail, sampler_Trail, (p - _Area.xy) / _Area.zw).r;
                trail += (fine - 0.5) * 0.3 + (grit - 0.5) * 0.16;
                half3 grass = SAMPLE_TEXTURE2D(_Grass, sampler_Grass, p * 0.4).rgb;
                grass = lerp(grass * half3(0.72, 0.86, 0.62), grass * half3(1.22, 1.12, 0.72), broad);
                half3 dirt = SAMPLE_TEXTURE2D(_Path, sampler_Path, p * 0.32).rgb * lerp(0.9, 1.1, broad);
                // Damp, darker soil where the grass meets the path.
                half3 rim = dirt * half3(0.62, 0.56, 0.46);
                half3 albedo = lerp(grass, rim, smoothstep(0.36, 0.44, trail));
                albedo = lerp(albedo, dirt, smoothstep(0.44, 0.68, trail));
                albedo = lerp(half3(0.13, 0.12, 0.08), albedo, smoothstep(-0.75, -0.12, i.world.y));
                half3 color = ForestLight(albedo, normalize(i.normal), i.world, 0.2, 0);
                return half4(MixFog(color, i.fog), 1);
            }
            ENDHLSL
        }
    }
}
