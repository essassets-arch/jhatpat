Shader "Jhatpat/Ghost"
{
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" }
        Cull Back
        ZWrite Off
        Blend One One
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
                float3 p : TEXCOORD0;
                float3 nVS : TEXCOORD1;
                float3 vVS : TEXCOORD2;
            };

            float _JhatpatTime;

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                float t = _JhatpatTime;
                float3 displaced = IN.positionOS.xyz + IN.normalOS * (0.03 * sin(t * 20.0 + IN.positionOS.y * 30.0));
                float3 posWS = TransformObjectToWorld(displaced);
                float3 posVS = TransformWorldToView(posWS);
                OUT.positionHCS = TransformWViewToHClip(posVS);
                OUT.p = IN.positionOS.xyz;
                OUT.nVS = mul((float3x3)UNITY_MATRIX_V, TransformObjectToWorldNormal(IN.normalOS));
                OUT.vVS = -posVS;
                return OUT;
            }

            float hash3(float3 q)
            {
                return frac(sin(dot(q, float3(12.98, 78.23, 37.71))) * 43758.54);
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float r = hash3(floor(IN.p * 42.0) + floor(_JhatpatTime * 9.0));
                if (r < 0.5) discard;
                float f = pow(1.0 - saturate(abs(dot(normalize(IN.nVS), normalize(IN.vVS)))), 1.5);
                float3 col = float3(0.25, 0.95, 0.95) * (0.75 + f * 1.3);
                return half4(col, 1.0);
            }
            ENDHLSL
        }
    }
}
