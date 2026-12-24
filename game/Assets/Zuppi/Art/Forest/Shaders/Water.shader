Shader "Zuppi/Water"
{
    Properties
    {
        _Deep ("Deep", Color) = (0.03, 0.42, 0.47, 1)
        _Shallow ("Shallow", Color) = (0.2, 0.78, 0.74, 1)
        _Foam ("Foam", Color) = (0.92, 1, 0.97, 1)
        _Fall ("Waterfall", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry+10" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog
            #include "Forest.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Deep, _Shallow, _Foam;
                half _Fall;
            CBUFFER_END
            struct Point { float4 clip : SV_POSITION; float3 world : TEXCOORD0; float2 uv : TEXCOORD1; half fog : TEXCOORD2; };
            Point Vert(float3 position : POSITION, float2 uv : TEXCOORD0)
            {
                Point o;
                o.world = TransformObjectToWorld(position);
                o.clip = TransformWorldToHClip(o.world);
                o.uv = uv;
                o.fog = ComputeFogFactor(o.clip.z);
                return o;
            }
            half4 Frag(Point i) : SV_Target
            {
                float t = ForestTime();
                half3 color;
                if (_Fall > 0.5)
                {
                    half streak = Noise(float2(i.uv.x * 11, i.uv.y * 5 + t * 1.6)) * 0.6 + Noise(float2(i.uv.x * 27, i.uv.y * 9 + t * 2.3)) * 0.4;
                    color = lerp(_Shallow.rgb * 1.05, _Foam.rgb, smoothstep(0.2, 0.62, streak + 0.25 * abs(i.uv.x - 0.5)));
                    color = lerp(_Foam.rgb, color, smoothstep(0, 0.16, i.uv.y));
                }
                else
                {
                    float2 p = i.world.xz;
                    float2 flow = float2(t * 0.22, t * 0.05);
                    float bend = Noise(p * 0.7 + flow) * 1.6;
                    half wave = Noise(float2(p.x * 0.9, p.y * 2.3) + bend + flow * 2);
                    half small = Noise(float2(p.x * 2.4, p.y * 6.2) - bend + flow * 3);
                    half3 view = normalize(_WorldSpaceCameraPos - i.world);
                    color = lerp(_Deep.rgb, _Shallow.rgb, saturate(wave * 0.75 + pow(1 - view.y, 3) * 0.35));
                    half crest = smoothstep(0.66, 0.72, small * 0.55 + wave * 0.45);
                    color = lerp(color, _Foam.rgb, crest * 0.55);
                    // Foam along the near and far banks of the crossing.
                    float edge = min(abs(p.y - 12.25), abs(p.y - 17.75)) + (small - 0.5) * 0.35;
                    color = lerp(color, _Foam.rgb, (1 - smoothstep(0.05, 0.2, edge)) * 0.75);
                }
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.world));
                color *= lerp(half3(0.5, 0.62, 0.72), 1.08, sun.shadowAttenuation);
                return half4(MixFog(color, i.fog * lerp(1, 1.0, _Fall)), 1);
            }
            ENDHLSL
        }
    }
}
