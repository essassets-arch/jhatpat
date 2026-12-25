Shader "Jhatpat/Outline"
{
    Properties
    {
        _OutlineWidth ("Outline Width", Float) = 0.026
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        Cull Front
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
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
            };

            float _OutlineWidth;

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                float3 posWS = TransformObjectToWorld(IN.positionOS.xyz);
                float3 posVS = TransformWorldToView(posWS);
                float3 normVS = normalize(mul((float3x3)UNITY_MATRIX_V, TransformObjectToWorldNormal(IN.normalOS)));
                posVS += normVS * _OutlineWidth * (-posVS.z) / 9.0;
                OUT.positionHCS = TransformWViewToHClip(posVS);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                // Exact ink color vec4(.035, .012, .075, 1.)
                return half4(0.035, 0.012, 0.075, 1.0);
            }
            ENDHLSL
        }
    }
}
