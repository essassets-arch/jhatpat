Shader "Jhatpat/Glow"
{
    Properties
    {
        _UseFog ("Use Fog", Float) = 1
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
                float4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float3 color : TEXCOORD0;
                float d : TEXCOORD1;
            };

            float4 _JhatpatFogColor;
            float _JhatpatFogDensity;
            float _UseFog;

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                float3 posWS = TransformObjectToWorld(IN.positionOS.xyz);
                float3 posVS = TransformWorldToView(posWS);
                OUT.positionHCS = TransformWViewToHClip(posVS);
                OUT.color = IN.color.rgb;
                OUT.d = length(posVS);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float3 c = IN.color * 1.18;
                if (_UseFog > 0.5)
                {
                    float f = 1.0 - exp(-IN.d * IN.d * _JhatpatFogDensity * _JhatpatFogDensity);
                    c = lerp(c, _JhatpatFogColor.rgb, f);
                }
                return half4(c, 1.0);
            }
            ENDHLSL
        }
    }
}
