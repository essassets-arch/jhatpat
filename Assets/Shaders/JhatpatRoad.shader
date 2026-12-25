Shader "Jhatpat/Road"
{
    Properties
    {
        _Day ("Day", Float) = 0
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
                float4 uv0 : TEXCOORD0; // (x, s, fly, lake)
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float4 q : TEXCOORD0;
                float d : TEXCOORD1;
            };

            float _JhatpatTime;
            float _JhatpatDay;
            float _JhatpatGhost;
            float _JhatpatFogDensity;
            float4 _JhatpatFogColor;
            float4 _JhatpatPlayerLight; // (x, s, yaw*1.1, on)
            float4 _JhatpatBoom;        // (x, s, v, 0)
            float4 _JhatpatRedLights[8];

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                float3 posWS = TransformObjectToWorld(IN.positionOS.xyz);
                float3 posVS = TransformWorldToView(posWS);
                OUT.positionHCS = TransformWViewToHClip(posVS);
                OUT.q = IN.uv0;
                OUT.d = length(posVS);
                return OUT;
            }

            float hash2(float2 p)
            {
                return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453);
            }

            float n2(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(
                    lerp(hash2(i), hash2(i + float2(1.0, 0.0)), f.x),
                    lerp(hash2(i + float2(0.0, 1.0)), hash2(i + float2(1.0, 1.0)), f.x),
                    f.y
                );
            }

            float ln(float x, float w, float a)
            {
                return 1.0 - smoothstep(w - a, w + a, abs(x));
            }

            float glslMod(float x, float y)
            {
                return x - y * floor(x / y);
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float4 q = IN.q;
                float d = IN.d;
                float x = q.x;
                float s = q.y;
                float ax = abs(x);
                float fly = q.z;
                float lake = q.w;
                float a = fwidth(x) * 0.8 + 0.004;
                float as_ = fwidth(s) * 0.8 + 0.01;
                float t = _JhatpatTime;
                float day = _JhatpatDay;
                float gho = _JhatpatGhost;

                static const float CROSS[9] = { 8.0, 400.0, 1530.0, 2060.0, 3080.0, 3400.0, 4420.0, 5060.0, 5620.0 };
                float cross_ = 0.0;
                [unroll]
                for (int ci = 0; ci < 9; ci++)
                {
                    cross_ = max(cross_, 1.0 - smoothstep(8.6, 9.2, abs(s - (CROSS[ci] + 15.0))));
                }

                float nz = n2(float2(x * 0.35, s * 0.12));
                float gr = n2(float2(x * 5.0, s * 5.0));
                float3 al = float3(0.30, 0.27, 0.33) * (0.78 + 0.3 * nz + 0.1 * gr * exp(-d * 0.03));
                float mk = 0.0;
                float3 mc = float3(0.95, 0.9, 0.86);
                bool road = (ax < 9.0) || (cross_ > 0.5 && ax < 44.0);

                if (road)
                {
                    float dash = step(frac(s / 11.0), 0.42);
                    mk = ln(ax - 4.5, 0.075, a) * dash * (1.0 - cross_);
                    float dl = ln(ax - 0.2, 0.07, a) * (1.0 - cross_);
                    mc = lerp(mc, float3(1.0, 0.66, 0.16), dl * fly);
                    mk = max(mk, dl);
                    float ed = ln(ax - 8.55, lerp(0.07, 0.13, fly), a) * (1.0 - cross_);
                    mc = lerp(mc, lerp(float3(0.95, 0.62, 0.16), float3(1.0, 1.0, 1.0), fly), ed);
                    mk = max(mk, ed * lerp(0.6, 1.0, fly));

                    [unroll]
                    for (int ci2 = 0; ci2 < 9; ci2++)
                    {
                        float u = s - CROSS[ci2];
                        float z = step(0.0, u) * step(u, 4.2) * step(frac((x + 9.0) / 1.5), 0.52) * step(ax, 8.4);
                        mk = max(mk, z * 0.8);
                        mk = max(mk, ln(u + 2.6, 0.22, as_) * step(ax, 8.6) * 0.8);
                    }
                    mk *= 0.75 + 0.25 * gr;
                    al = lerp(al, mc, mk * 0.8);
                    float wheelRut = abs(ax - 4.5) - 2.0;
                    al *= 1.0 - 0.12 * exp(-(wheelRut * wheelRut) * 2.0);
                }
                else if (ax < 9.62)
                {
                    float b = step(0.5, frac(s / 5.0));
                    al = lerp(float3(0.06, 0.05, 0.09), float3(0.85, 0.82, 0.85), b);
                    if (fly > 0.5) al = float3(0.4, 0.36, 0.45);
                }
                else if (ax < 16.0)
                {
                    float2 g = frac(float2(x / 1.4, s / 1.4));
                    float j = step(0.05, g.x) * step(0.05, g.y);
                    al = float3(0.36, 0.27, 0.29) * (0.7 + 0.3 * j) * (0.85 + 0.25 * nz);
                }
                else
                {
                    al = lerp(float3(0.10, 0.17, 0.10), float3(0.2, 0.15, 0.24), step(lake, -0.5)) * (0.7 + 0.5 * nz);
                }

                float zone = n2(float2(s * 0.013, 3.0));
                float zo2 = n2(float2(s * 0.02, 9.0));
                float3 L = float3(0.13, 0.115, 0.36) + float3(0.12, 0.035, 0.13) * zone;
                float ls = glslMod(s + 18.0, 36.0) - 18.0;
                float rs = glslMod(s, 36.0) - 18.0;
                float pw = exp(-(ls * ls * 0.016 + (x + 7.5) * (x + 7.5) * 0.030))
                         + exp(-(rs * rs * 0.016 + (x - 7.5) * (x - 7.5) * 0.030));
                L += lerp(float3(1.35, 0.86, 0.62), float3(1.1, 0.56, 0.76), zo2 * zo2 * 0.8) * pw * (0.6 + 0.5 * zone);

                if (ax > 9.0)
                {
                    L += float3(0.9, 0.42, 0.5) * exp(-abs(ax - 15.0) * 0.35) * (1.0 - step(16.0, ax)) * (1.0 - step(0.5, abs(lake))) * 0.9;
                }

                float4 pl = _JhatpatPlayerLight;
                float dx = x - pl.x;
                float ds = s - pl.y;
                float2 r = float2(dx - ds * pl.z, ds);
                float cone = smoothstep(-1.0, 5.0, ds) * exp(-ds * 0.045) * exp(-(r.x * r.x) / (1.2 + max(ds, 0.0) * 0.55));
                float3 hc = lerp(float3(1.0, 0.95, 0.88), float3(0.2, 1.0, 1.0), gho);
                L += hc * cone * (1.2 - 0.5 * gho) * pl.w + hc * exp(-(dx * dx * 0.35 + ds * ds * 0.05)) * (0.45 + gho * 0.25);
                if (gho > 0.01)
                {
                    L += float3(-0.05, 0.42, 0.5) * gho * exp(-(dx * dx * 0.014 + ds * ds * 0.006));
                }

                [unroll]
                for (int i = 0; i < 8; i++)
                {
                    float2 p = float2(x - _JhatpatRedLights[i].x, s - _JhatpatRedLights[i].y + 4.2);
                    L += float3(1.1, 0.05, 0.17) * _JhatpatRedLights[i].z * exp(-(p.x * p.x * 0.16 + p.y * p.y * 0.06));
                }

                L = lerp(L, float3(1.75, 1.62, 1.45) * (0.9 + 0.2 * zone) + float3(0.0, 0.3, 0.34) * gho * exp(-(dx * dx * 0.014 + ds * ds * 0.006)), day);
                float2 bb = float2(x - _JhatpatBoom.x, s - _JhatpatBoom.y);
                L += float3(3.0, 1.4, 0.4) * _JhatpatBoom.z * exp(-dot(bb, bb) * 0.012);

                float3 c = al * L;
                if (!road && ax > 9.0 && ax < 9.62 && fly < 0.5)
                {
                    c += float3(0.9, 0.88, 1.0) * ln(ax - 9.12, 0.05, a) * 0.8;
                }
                if (lake > 0.5 && ax > 21.0)
                {
                    float w = n2(float2(x * 0.5 + t * 0.4, s * 0.18)) * 0.6 + n2(float2(x * 1.4 - t * 0.5, s * 0.5)) * 0.4;
                    c = lerp(
                        lerp(float3(0.012, 0.07, 0.30), float3(0.03, 0.22, 0.62), w),
                        lerp(float3(0.03, 0.33, 0.52), float3(0.16, 0.62, 0.78), w),
                        day
                    ) + float3(0.8, 0.4, 0.9) * pow(w, 9.0) * 2.0;
                }

                float f = 1.0 - exp(-d * d * _JhatpatFogDensity * _JhatpatFogDensity);
                c = lerp(c, _JhatpatFogColor.rgb, f);
                return half4(c, 1.0);
            }
            ENDHLSL
        }
    }
}
