#ifndef ZUPPI_FOREST_INCLUDED
#define ZUPPI_FOREST_INCLUDED
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

// Set by ForestSettings. 1 holds wind, water and light rays still.
float _ForestStill;

float ForestTime() { return _Time.y * (1 - _ForestStill); }

float3 Sway(float3 world, float weight)
{
    float t = ForestTime();
    float gust = sin(t * 1.1 + world.x * 0.35 + world.z * 0.25);
    float flutter = sin(t * 2.7 + world.x * 1.9 + world.z * 2.3 + world.y);
    world.xz += float2(0.035, 0.02) * weight * (gust + 0.35 * flutter);
    return world;
}

float Hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }

float Noise(float2 p)
{
    float2 i = floor(p), f = frac(p);
    f = f * f * (3 - 2 * f);
    return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + 1), f.x), f.y);
}

// Soft wrapped sunlight over a colored sky. glow lets leaves pass light from behind.
half3 ForestLight(half3 albedo, half3 normal, float3 world, half wrap, half glow)
{
    Light sun = GetMainLight(TransformWorldToShadowCoord(world));
    half shade = sun.shadowAttenuation;
    half facing = dot(normal, sun.direction);
    half lit = saturate((facing + wrap) / (1 + wrap));
    half3 view = normalize(_WorldSpaceCameraPos - world);
    half through = pow(saturate(dot(-view, sun.direction) * 0.5 + 0.5), 3) * glow;
    half3 sky = SampleSH(normal);
    half3 color = albedo * (sky + sun.color * shade * lit);
    color += albedo * half3(1.0, 1.05, 0.45) * sun.color * through * (0.35 + 0.65 * shade);
    return color;
}
#endif
