Shader "Jhatpat/Toon"
{
    Properties
    {
        _LightDir ("Light Dir", Vector) = (-3, 5, -6, 0)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        Cull Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float3 normalWS : TEXCOORD0;
                float3 color : TEXCOORD1;
            };

            float4 _LightDir;

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.color = IN.color.rgb;
                return OUT;
            }

            half4 frag(Varyings IN, half facing : VFACE) : SV_Target
            {
                float3 N = normalize(IN.normalWS) * (facing >= 0 ? 1.0 : -1.0);
                float3 L = normalize(_LightDir.xyz);
                float ndl = saturate(dot(N, L));

                // 4-step toon ramp matching Uint8Array([105, 175, 255, 255]) / 255
                float stepVal = ndl < 0.25 ? (105.0 / 255.0) : (ndl < 0.50 ? (175.0 / 255.0) : 1.0);

                // HemisphereLight('#fff', '#ffb0c8', 1.9) + DirectionalLight('#fff', 2.2)
                float hemiW = N.y * 0.5 + 0.5;
                float3 groundCol = float3(1.0, 0.434, 0.578); // linear #ffb0c8
                float3 hemi = lerp(groundCol, float3(1.0, 1.0, 1.0), hemiW) * 0.72;
                float3 dirL = float3(1.0, 1.0, 1.0) * (stepVal * 0.78);

                float3 c = IN.color * (hemi + dirL);
                return half4(c, 1.0);
            }
            ENDHLSL
        }
    }
}
