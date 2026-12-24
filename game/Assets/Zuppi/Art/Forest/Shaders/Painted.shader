Shader "Zuppi/Painted"
{
    Properties
    {
        [MainTexture] _BaseMap ("Texture under the paint", 2D) = "white" {}
        [MainColor] _BaseColor ("Tint", Color) = (1, 1, 1, 1)
        _Leaf ("Leaf: alpha is wind, not paint", Range(0, 1)) = 0
        _Glow ("Light through leaves", Range(0, 1)) = 0
        _Wrap ("Soft light", Range(0, 1)) = 0.35
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }
        HLSLINCLUDE
        #include "Forest.hlsl"
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor;
            half _Leaf, _Glow, _Wrap;
        CBUFFER_END
        struct Input { float3 position : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; half4 paint : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
        ENDHLSL

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog
            struct Point { float4 clip : SV_POSITION; float2 uv : TEXCOORD0; float3 world : TEXCOORD1; half3 normal : TEXCOORD2; half4 paint : COLOR; half fog : TEXCOORD3; };
            Point Vert(Input input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                Point o;
                o.world = Sway(TransformObjectToWorld(input.position), input.paint.a * _Leaf);
                o.clip = TransformWorldToHClip(o.world);
                o.normal = TransformObjectToWorldNormal(input.normal);
                o.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                o.paint = half4(pow(abs(input.paint.rgb), 2.2), input.paint.a);
                o.fog = ComputeFogFactor(o.clip.z);
                return o;
            }
            half4 Frag(Point i) : SV_Target
            {
                half3 grain = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb;
                half3 albedo = lerp(lerp(grain * i.paint.rgb, i.paint.rgb, i.paint.a), i.paint.rgb, _Leaf) * _BaseColor.rgb;
                half3 color = ForestLight(albedo, normalize(i.normal), i.world, _Wrap, _Glow);
                return half4(MixFog(color, i.fog), 1);
            }
            ENDHLSL
        }

        Pass
        {
            Tags { "LightMode" = "ShadowCaster" }
            ColorMask 0
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            struct Caster { float4 clip : SV_POSITION; float2 ground : TEXCOORD0; };
            Caster Vert(Input input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                float3 world = Sway(TransformObjectToWorld(input.position), input.paint.a * _Leaf);
                float4 clip = TransformWorldToHClip(ApplyShadowBias(world, TransformObjectToWorldNormal(input.normal), _LightDirection));
                #if UNITY_REVERSED_Z
                clip.z = min(clip.z, clip.w * UNITY_NEAR_CLIP_VALUE);
                #else
                clip.z = max(clip.z, clip.w * UNITY_NEAR_CLIP_VALUE);
                #endif
                Caster o;
                o.clip = clip;
                // Where this point's shadow meets the ground, so gaps line up through the whole crown.
                o.ground = world.xz - _LightDirection.xz / max(_LightDirection.y, 0.2) * world.y;
                return o;
            }
            half4 Frag(Caster i) : SV_Target
            {
                // Open the crowns with patches of sun.
                half gap = Noise(i.ground * 0.85) * 0.7 + Noise(i.ground * 2.1) * 0.3;
                clip(_Leaf > 0.5 ? 0.5 - gap : 1);
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            float4 Vert(Input input) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(input);
                return TransformWorldToHClip(Sway(TransformObjectToWorld(input.position), input.paint.a * _Leaf));
            }
            half4 Frag(float4 clip : SV_POSITION) : SV_Target { return clip.z; }
            ENDHLSL
        }
    }
}
