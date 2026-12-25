Shader "Jhatpat/Sky"
{
    SubShader
    {
        Tags { "RenderType"="Background" "RenderPipeline"="UniversalPipeline" "Queue"="Background" }
        Cull Front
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
                float3 p0 : TEXCOORD0;
            };

            float4 _JhatpatFogColor;
            float _JhatpatDay;

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.p0 = IN.positionOS.xyz;
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                return OUT;
            }

            float hash3(float3 q)
            {
                return frac(sin(dot(q, float3(12.98, 78.23, 37.71))) * 43758.54);
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float3 p = normalize(IN.p0);
                float y = p.y;
                float3 f = _JhatpatFogColor.rgb;
                float day = _JhatpatDay;

                float3 c = lerp(f, float3(0.105, 0.03, 0.30), smoothstep(0.0, 0.22, y));
                c = lerp(c, float3(0.022, 0.014, 0.13), smoothstep(0.18, 0.6, y));

                float3 q = p * 170.0;
                float3 i = floor(q);
                float s = step(0.9976, hash3(i)) * smoothstep(0.45, 0.05, length(frac(q) - 0.5)) * step(0.1, y);
                c += s * float3(0.9, 0.85, 1.0);

                float3 daySky = lerp(f, lerp(float3(0.30, 0.62, 0.95), float3(0.06, 0.30, 0.78), smoothstep(0.2, 0.7, y)), smoothstep(-0.02, 0.26, y));
                c = lerp(c, daySky, day);

                // In Unity +Z forward, moon/sun positioned ahead-right-up (+0.38, +0.30, +0.87)
                float3 m = normalize(float3(0.38, 0.30, 0.87));
                float k = dot(p, m);
                c += float3(1.0, 0.95, 0.9) * smoothstep(0.99915, 0.99935, k) * 1.3
                   + lerp(float3(0.35, 0.2, 0.6), float3(0.7, 0.5, 0.25), day) * exp((k - 1.0) * 420.0) * 0.5;

                return half4(c, 1.0);
            }
            ENDHLSL
        }
    }
}
