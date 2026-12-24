Shader "Zuppi/Sky"
{
    Properties
    {
        _Top ("Top", Color) = (0.25, 0.6, 0.9, 1)
        _Horizon ("Horizon", Color) = (0.72, 0.9, 0.93, 1)
        _Cloud ("Cloud", Color) = (1, 0.99, 0.95, 1)
    }
    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Forest.hlsl"
            half4 _Top, _Horizon, _Cloud;
            struct Point { float4 clip : SV_POSITION; float3 dir : TEXCOORD0; };
            Point Vert(float3 position : POSITION)
            {
                Point o;
                o.clip = TransformObjectToHClip(position);
                o.dir = position;
                return o;
            }
            half4 Frag(Point i) : SV_Target
            {
                float3 d = normalize(i.dir);
                half3 color = lerp(_Horizon.rgb, _Top.rgb, pow(saturate(d.y * 1.9), 0.75));
                float2 p = d.xz / max(d.y + 0.22, 0.05);
                half cloud = Noise(p * 1.7) * 0.6 + Noise(p * 3.9) * 0.3 + Noise(p * 8) * 0.1;
                color = lerp(color, _Cloud.rgb, smoothstep(0.55, 0.72, cloud) * smoothstep(0.0, 0.14, d.y) * 0.85);
                return half4(color, 1);
            }
            ENDHLSL
        }
    }
}
