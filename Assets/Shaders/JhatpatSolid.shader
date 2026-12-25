Shader "Jhatpat/Solid"
{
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
                float3 posWS : TEXCOORD1;
                float3 color : TEXCOORD2;
                float d : TEXCOORD3;
            };

            float4 _JhatpatFogColor;
            float _JhatpatFogDensity;
            float4 _JhatpatHemiSky;
            float4 _JhatpatHemiGround;
            float _JhatpatHemiIntensity;
            float4 _JhatpatSunDir;
            float4 _JhatpatSunColor;
            float _JhatpatSunIntensity;
            float4 _JhatpatHeadlightPos;
            float4 _JhatpatHeadlightColor;
            float _JhatpatHeadlightIntensity;
            float4 _JhatpatBoomPos;
            float _JhatpatBoomIntensity;

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                float3 posWS = TransformObjectToWorld(IN.positionOS.xyz);
                float3 posVS = TransformWorldToView(posWS);
                OUT.positionHCS = TransformWViewToHClip(posVS);
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.posWS = posWS;
                OUT.color = IN.color.rgb;
                OUT.d = length(posVS);
                return OUT;
            }

            half4 frag(Varyings IN, half facing : VFACE) : SV_Target
            {
                float3 N = normalize(IN.normalWS) * (facing >= 0 ? 1.0 : -1.0);
                float3 al = IN.color;

                // Hemisphere light matching Three.js HemisphereLight
                float hemiW = N.y * 0.5 + 0.5;
                float3 lighting = lerp(_JhatpatHemiGround.rgb, _JhatpatHemiSky.rgb, hemiW) * _JhatpatHemiIntensity;

                // Directional light matching Three.js DirectionalLight (diffuse / PI in Three.js Lambert, balanced for URP)
                float ndl = max(0.0, dot(N, normalize(_JhatpatSunDir.xyz)));
                lighting += _JhatpatSunColor.rgb * (ndl * _JhatpatSunIntensity * 0.65);

                // Player headlight point light
                float3 toH = _JhatpatHeadlightPos.xyz - IN.posWS;
                float dH = length(toH);
                if (dH < 30.0 && _JhatpatHeadlightIntensity > 0.01)
                {
                    float att = pow(saturate(1.0 - dH / 30.0), 2.0) / (1.0 + dH * dH * 0.08);
                    float nH = max(0.0, dot(N, toH / max(dH, 0.001)));
                    lighting += _JhatpatHeadlightColor.rgb * (nH * att * _JhatpatHeadlightIntensity * 0.14);
                }

                // Sutli bomb flash
                if (_JhatpatBoomIntensity > 0.01)
                {
                    float3 toB = _JhatpatBoomPos.xyz - IN.posWS;
                    float dB = length(toB);
                    float attB = pow(saturate(1.0 - dB / 50.0), 2.0);
                    lighting += float3(1.0, 0.52, 0.16) * (attB * _JhatpatBoomIntensity * 2.5);
                }

                float3 c = al * lighting * 0.45;
                float f = 1.0 - exp(-IN.d * IN.d * _JhatpatFogDensity * _JhatpatFogDensity);
                c = lerp(c, _JhatpatFogColor.rgb, f);
                return half4(c, 1.0);
            }
            ENDHLSL
        }
    }
}
