
Shader "X8/PaletteSwap"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)

        _Flash ("Flash", Range(0,1)) = 0
        _Charge ("Charge", Range(0,1)) = 0
        [Gamma] _ChargeColor ("Charge Color", Color) = (1,1,1,1)
        _Alert ("Alert", Float) = 0
        _Alpha ("Alpha", Range(0,1)) = 1
        _Tolerance ("Tolerance", Float) = 0.01

        // Cores originais
        [Gamma] _Main1 ("MainColor1", Color) = (0,0.501961,0.972549,1)
        [Gamma] _Main2 ("MainColor2", Color) = (0,0.25098,0.941176,1)
        [Gamma] _Main3 ("MainColor3", Color) = (0.12549,0.188235,0.501961,1)
        [Gamma] _Main4 ("MainColor4", Color) = (0.470588,0.847059,0.941176,1)
        [Gamma] _Main5 ("MainColor5", Color) = (0.313726,0.627451,0.941176,1)
        [Gamma] _Main6 ("MainColor6", Color) = (0.0941176,0.345098,0.690196,1)

        // Cores de destino
        [Gamma] _R1 ("R_MainColor1", Color) = (0,0.501961,0.972549,1)
        [Gamma] _R2 ("R_MainColor2", Color) = (0,0.25098,0.941176,1)
        [Gamma] _R3 ("R_MainColor3", Color) = (0.12549,0.188235,0.501961,1)
        [Gamma] _R4 ("R_MainColor4", Color) = (0.470588,0.847059,0.941176,1)
        [Gamma] _R5 ("R_MainColor5", Color) = (0.313726,0.627451,0.941176,1)
        [Gamma] _R6 ("R_MainColor6", Color) = (0.0941176,0.345098,0.690196,1)

        // Cristais
        [Gamma] _Crystal1 ("CrystalColor1", Color) = (0.909804,1,0.733333,1)
        [Gamma] _Crystal2 ("CrystalColor2", Color) = (0.541176,0.854902,0.341176,1)
        [Gamma] _Crystal3 ("CrystalColor3", Color) = (0.207843,0.619608,0.415686,1)

        [Gamma] _RCrystal1 ("R_CrystalColor1", Color) = (0.941176,0.941176,0.941176,1)
        [Gamma] _RCrystal2 ("R_CrystalColor2", Color) = (0.941176,0.25098,0.0627451,1)
        [Gamma] _RCrystal3 ("R_CrystalColor3", Color) = (0.447059,0.133333,0.215686,1)
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
            "IgnoreProjector" = "True"
            "PreviewType" = "Plane"
            "CanUseSpriteAtlas" = "True"
        }

        Cull Off
        ZWrite Off
        Blend One OneMinusSrcAlpha

        Pass
        {
            Tags
            {
                "LightMode" = "Universal2D"
            }

            HLSLPROGRAM

            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)

                float4 _Color;

                float _Flash;
                float _Charge;
                float4 _ChargeColor;
                float _Alert;
                float _Alpha;
                float _Tolerance;

                float4 _Main1, _Main2, _Main3;
                float4 _Main4, _Main5, _Main6;

                float4 _R1, _R2, _R3;
                float4 _R4, _R5, _R6;

                float4 _Crystal1, _Crystal2, _Crystal3;
                float4 _RCrystal1, _RCrystal2, _RCrystal3;

            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            // Gamma / Linear conversion
            float3 ToGamma(float3 c)
            {
                #if defined(UNITY_COLORSPACE_GAMMA)
                    return c;
                #else
                    return lerp(
                        c * 12.92,
                        1.055 * pow(max(c, 0.0), 1.0 / 2.4) - 0.055,
                        step(0.0031308, c)
                    );
                #endif
            }

            float3 ToLinear(float3 c)
            {
                #if defined(UNITY_COLORSPACE_GAMMA)
                    return c;
                #else
                    return lerp(
                        c / 12.92,
                        pow(max((c + 0.055) / 1.055, 0.0), 2.4),
                        step(0.04045, c)
                    );
                #endif
            }

            Varyings vert(Attributes v)
            {
                Varyings o;

                o.positionHCS = TransformObjectToHClip(v.positionOS.xyz);
                o.uv = v.uv;
                o.color = v.color * _Color;

                return o;
            }

            // Substituição exata com tolerância por canal
            float3 Replace(
                float3 col,
                float3 key,
                float3 replacement,
                float tolerance,
                out bool hit)
            {
                float3 d = abs(col - key);

                hit = max(d.x, max(d.y, d.z)) <= tolerance;

                return hit ? replacement : col;
            }

            float4 frag(Varyings i) : SV_Target
            {
                float4 tex = SAMPLE_TEXTURE2D(
                    _MainTex,
                    sampler_MainTex,
                    i.uv
                );

                // Textura e propriedades comparadas em sRGB
                float3 col = ToGamma(tex.rgb);

                float tol = _Tolerance;
                float T = _Time.y;

                // Alerta dos cristais
                float alertMul = _Alert <= 0.0
                    ? 1.0
                    : (cos(T * 8.5) + 1.4) * (_Alert * 1.5);

                bool h;
                bool done = false;

                // Converte as cores de origem e destino
                // para o mesmo espaço Gamma.

                if (!done)
                {
                    float3 r = Replace(
                        col,
                        ToGamma(_Crystal1.rgb),
                        ToGamma(_RCrystal1.rgb) * alertMul,
                        tol,
                        h
                    );

                    if (h) { col = r; done = true; }
                }

                if (!done)
                {
                    float3 r = Replace(
                        col,
                        ToGamma(_Crystal2.rgb),
                        ToGamma(_RCrystal2.rgb) * alertMul,
                        tol,
                        h
                    );

                    if (h) { col = r; done = true; }
                }

                if (!done)
                {
                    float3 r = Replace(
                        col,
                        ToGamma(_Crystal3.rgb),
                        ToGamma(_RCrystal3.rgb) * alertMul,
                        tol,
                        h
                    );

                    if (h) { col = r; done = true; }
                }

                if (!done)
                {
                    float3 r = Replace(col, ToGamma(_Main1.rgb), ToGamma(_R1.rgb), tol, h);
                    if (h) { col = r; done = true; }
                }

                if (!done)
                {
                    float3 r = Replace(col, ToGamma(_Main2.rgb), ToGamma(_R2.rgb), tol, h);
                    if (h) { col = r; done = true; }
                }

                if (!done)
                {
                    float3 r = Replace(col, ToGamma(_Main3.rgb), ToGamma(_R3.rgb), tol, h);
                    if (h) { col = r; done = true; }
                }

                if (!done)
                {
                    float3 r = Replace(col, ToGamma(_Main4.rgb), ToGamma(_R4.rgb), tol, h);
                    if (h) { col = r; done = true; }
                }

                if (!done)
                {
                    float3 r = Replace(col, ToGamma(_Main5.rgb), ToGamma(_R5.rgb), tol, h);
                    if (h) { col = r; done = true; }
                }

                if (!done)
                {
                    float3 r = Replace(col, ToGamma(_Main6.rgb), ToGamma(_R6.rgb), tol, h);
                    if (h) { col = r; done = true; }
                }

                // Pulso de carga
                float chargePulse =
                    step(0.8, abs(cos(T * 42.0))) * _Charge;

                if (chargePulse >= 0.5)
                {
                    float mask =
                        dot(col, float3(1,1,1) / 3.0) < 0.3
                        ? 1.0 : 0.0;

                    float3 chargeColor = ToGamma(_ChargeColor.rgb);

                    col = max(
                        min(chargeColor, mask.xxx),
                        col
                    );
                }

                // Invencibilidade
                float a = tex.a;

                if (_Alpha < 1.0)
                {
                    a = tex.a *
                        floor((cos(T * 120.0) + 1.0) * 0.5 + 0.5);
                }

                // Flash
                if (_Flash > 0.55)
                {
                    col = _Flash.xxx;
                    a = tex.a;
                }
                else if (_Flash > 0.45)
                {
                    col = 0;
                    a = 0;
                }

                // Resultado
                float3 outRgb = ToLinear(saturate(col));

                outRgb *= i.color.rgb;
                a *= i.color.a;

                return float4(outRgb * a, a);
            }

            ENDHLSL
        }
    }

    Fallback "Sprites/Default"
}