Shader "Jhatpat/PosterBg"
{
    Properties
    {
        _Center ("Center", Vector) = (0.68, 0.45, 0, 0)
    }
    SubShader
    {
        Tags { "RenderType"="Background" "RenderPipeline"="UniversalPipeline" "Queue"="Background" }
        Cull Off
        ZTest Always
        ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
            };

            float _JhatpatTime;
            float4 _Center;

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                // Fullscreen clip-space quad at far plane
                OUT.positionHCS = float4(IN.positionOS.xy * 2.0, UNITY_RAW_FAR_CLIP_VALUE, 1.0);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float2 r = _ScreenParams.xy;
                float2 fragCoord = IN.positionHCS.xy;
                #if UNITY_UV_STARTS_AT_TOP
                fragCoord.y = r.y - fragCoord.y;
                #endif

                float2 u = fragCoord / r;
                float2 c = _Center.xy;
                float2 d = (u - c) * float2(r.x / r.y, 1.0);
                float an = atan2(d.y, d.x);
                float q = length(d);

                float ray = smoothstep(-0.06, 0.06, sin(an * 13.0 + _JhatpatTime * 0.12));
                float3 k = lerp(float3(1.0, 0.50, 0.02), float3(1.0, 0.40, 0.015), ray * smoothstep(0.15, 0.9, q));
                k = lerp(float3(1.0, 0.72, 0.12), k, smoothstep(0.0, 0.75, q));

                float z = r.y / 46.0;
                float2x2 rot = float2x2(0.8, 0.6, -0.6, 0.8);
                float2 g = mul(rot, fragCoord) / z;
                float dot_ = length(frac(g) - 0.5);
                float sz = 0.52 * smoothstep(0.62, 1.35, q + 0.12 * sin(an * 3.0));
                k = lerp(k, float3(0.86, 0.05, 0.24), (1.0 - smoothstep(sz - 0.06, sz + 0.02, dot_)) * step(0.03, sz));

                return half4(k, 1.0);
            }
            ENDHLSL
        }
    }
}
