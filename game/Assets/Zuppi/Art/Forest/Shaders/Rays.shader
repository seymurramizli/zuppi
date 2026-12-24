Shader "Zuppi/Rays"
{
    Properties { _Color ("Color", Color) = (1, 0.86, 0.5, 0.22) }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend One One
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Forest.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
            CBUFFER_END
            struct Point { float4 clip : SV_POSITION; float2 uv : TEXCOORD0; float3 world : TEXCOORD1; };
            Point Vert(float3 position : POSITION, float2 uv : TEXCOORD0)
            {
                Point o;
                o.world = TransformObjectToWorld(position);
                o.clip = TransformWorldToHClip(o.world);
                o.uv = uv;
                return o;
            }
            half4 Frag(Point i) : SV_Target
            {
                half across = sin(saturate(i.uv.x) * PI);
                half along = smoothstep(0, 0.45, i.uv.y) * smoothstep(1, 0.8, i.uv.y);
                half slow = 0.85 + 0.15 * sin(ForestTime() * 0.4 + i.world.x);
                half near = smoothstep(1.5, 5, distance(_WorldSpaceCameraPos, i.world));
                return half4(_Color.rgb * _Color.a * across * across * along * slow * near, 0);
            }
            ENDHLSL
        }
    }
}
