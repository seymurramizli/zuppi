// A flat color drawn over the plants around it, and still behind anything clearly nearer, such as the explorer.
Shader "Zuppi/Marker"
{
    Properties
    {
        _BaseColor ("Color", Color) = (1, 0.74, 0.34, 1)
        _Reach ("Metres of plants to show through", Range(0, 3)) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half _Reach;
            CBUFFER_END
            float4 Vert(float3 position : POSITION) : SV_POSITION
            {
                float3 world = TransformObjectToWorld(position);
                float4 clip = TransformWorldToHClip(world);
                // Borrow the depth of a point nearer the camera, and stay in the same place on screen.
                float3 toward = _WorldSpaceCameraPos - world;
                float away = length(toward);
                float4 near = TransformWorldToHClip(world + toward / away * min(_Reach, away * 0.5));
                clip.z = near.z / near.w * clip.w;
                return clip;
            }
            half4 Frag() : SV_Target { return half4(_BaseColor.rgb, 1); }
            ENDHLSL
        }
    }
}
