Shader "X8/PaletteSwapURP"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)

        _Flash ("Flash", Range(0,1)) = 0
        _Charge ("Charge", Range(0,1)) = 0
        _ChargeColor ("Color", Color) = (1,1,1,1)
        _Alert ("Alert", Float) = 0
        _Alpha ("Alpha", Range(0,1)) = 1
        _Tolerance ("Tolerance", Float) = 0.01

        _Main1 ("MainColor1", Color) = (0,0.501961,0.972549,1)
        _Main2 ("MainColor2", Color) = (0,0.25098,0.941176,1)
        _Main3 ("MainColor3", Color) = (0.12549,0.188235,0.501961,1)
        _Main4 ("MainColor4", Color) = (0.470588,0.847059,0.941176,1)
        _Main5 ("MainColor5", Color) = (0.313726,0.627451,0.941176,1)
        _Main6 ("MainColor6", Color) = (0.0941176,0.345098,0.690196,1)

        _R1 ("R_MainColor1", Color) = (0,0.501961,0.972549,1)
        _R2 ("R_MainColor2", Color) = (0,0.25098,0.941176,1)
        _R3 ("R_MainColor3", Color) = (0.12549,0.188235,0.501961,1)
        _R4 ("R_MainColor4", Color) = (0.470588,0.847059,0.941176,1)
        _R5 ("R_MainColor5", Color) = (0.313726,0.627451,0.941176,1)
        _R6 ("R_MainColor6", Color) = (0.0941176,0.345098,0.690196,1)

        _Crystal1 ("CrystalColor1", Color) = (0.909804,1,0.733333,1)
        _Crystal2 ("CrystalColor2", Color) = (0.541176,0.854902,0.341176,1)
        _Crystal3 ("CrystalColor3", Color) = (0.207843,0.619608,0.415686,1)

        _RCrystal1 ("R_CrystalColor1", Color) = (0.941176,0.941176,0.941176,1)
        _RCrystal2 ("R_CrystalColor2", Color) = (0.941176,0.25098,0.0627451,1)
        _RCrystal3 ("R_CrystalColor3", Color) = (0.447059,0.133333,0.215686,1)
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
            "IgnoreProjector" = "True"
            "CanUseSpriteAtlas" = "True"
        }

        Cull Off
        ZWrite Off
        Blend One OneMinusSrcAlpha

        Pass
        {
            Tags { "LightMode" = "Universal2D" }

            HLSLPROGRAM

            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)

                float4 _Color;
                float4 _ChargeColor;

                float _Flash;
                float _Charge;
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
                    float3 low = c * 12.92;
                    float3 high =
                        1.055 * pow(max(c, 0.0), 1.0 / 2.4) - 0.055;

                    return lerp(high, low, step(c, 0.0031308));
                #endif
            }

            float3 ToLinear(float3 c)
            {
                #if defined(UNITY_COLORSPACE_GAMMA)
                    return c;
                #else
                    float3 low = c / 12.92;
                    float3 high =
                        pow(max((c + 0.055) / 1.055, 0.0), 2.4);

                    return lerp(high, low, step(c, 0.04045));
                #endif
            }

            // Godot roundEven()

            float RoundEven(float x)
            {
                float f = floor(x);
                float d = x - f;

                if (d < 0.5) return f;
                if (d > 0.5) return f + 1.0;

                return (fmod(abs(f), 2.0) < 0.5)
                    ? f
                    : f + 1.0;
            }

            Varyings vert(Attributes v)
            {
                Varyings o;

                o.positionHCS =
                    TransformObjectToHClip(v.positionOS.xyz);

                o.uv = v.uv;
                o.color = v.color * _Color;

                return o;
            }

            // Godot replace()

            bool Replace(
                float3 color,
                float3 key,
                float3 replacement,
                float tolerance,
                out float3 output)
            {
                float3 diff = color - key;

                float m = max(
                    max(abs(diff.r), abs(diff.g)),
                    abs(diff.b)
                );

                if (m <= tolerance)
                {
                    output = replacement;
                    return true;
                }

                output = color;
                return false;
            }

            float4 frag(Varyings i) : SV_Target
            {
                float4 tex = SAMPLE_TEXTURE2D(
                    _MainTex,
                    sampler_MainTex,
                    i.uv
                );

                float T = _Time.y;
                float tol = _Tolerance;

                // Texture em espaço Gamma para comparação.
                float3 currentColor = ToGamma(tex.rgb);

                float3 finalColor = currentColor;
                float3 result;

                // ALERTA DOS CRISTAIS

                float alertMul = 1.0;

                if (_Alert > 0.0)
                {
                    alertMul =
                        (cos(T * 8.5) + 1.4) *
                        (_Alert * 1.5);
                }

                // CRISTAIS: prioridade sobre cores principais

                if (Replace(
                    currentColor,
                    ToGamma(_Crystal1.rgb),
                    ToGamma(_RCrystal1.rgb) * alertMul,
                    tol,
                    result))
                {
                    finalColor = result;
                }
                else if (Replace(
                    currentColor,
                    ToGamma(_Crystal2.rgb),
                    ToGamma(_RCrystal2.rgb) * alertMul,
                    tol,
                    result))
                {
                    finalColor = result;
                }
                else if (Replace(
                    currentColor,
                    ToGamma(_Crystal3.rgb),
                    ToGamma(_RCrystal3.rgb) * alertMul,
                    tol,
                    result))
                {
                    finalColor = result;
                }

                // PALETA PRINCIPAL

                else if (Replace(
                    currentColor, ToGamma(_Main1.rgb),
                    ToGamma(_R1.rgb), tol, result))
                {
                    finalColor = result;
                }
                else if (Replace(
                    currentColor, ToGamma(_Main2.rgb),
                    ToGamma(_R2.rgb), tol, result))
                {
                    finalColor = result;
                }
                else if (Replace(
                    currentColor, ToGamma(_Main3.rgb),
                    ToGamma(_R3.rgb), tol, result))
                {
                    finalColor = result;
                }
                else if (Replace(
                    currentColor, ToGamma(_Main4.rgb),
                    ToGamma(_R4.rgb), tol, result))
                {
                    finalColor = result;
                }
                else if (Replace(
                    currentColor, ToGamma(_Main5.rgb),
                    ToGamma(_R5.rgb), tol, result))
                {
                    finalColor = result;
                }
                else if (Replace(
                    currentColor, ToGamma(_Main6.rgb),
                    ToGamma(_R6.rgb), tol, result))
                {
                    finalColor = result;
                }

                // CARGA
                // roundEven(abs(cos(TIME * 42) - 0.3))

                // original Godot: roundEven(abs(cos(TIME*42)) - 0.3)
                float chargeSignal =
                    RoundEven(abs(cos(T * 42.0)) - 0.3);

                float chargeValue = chargeSignal * _Charge;

                float brightness = dot(
                    finalColor,
                    float3(0.333333, 0.333333, 0.333333)
                );

                float mask = brightness <= 0.3 + 0.00001
                    ? 1.0
                    : 0.0;

                float3 chargeColor = ToGamma(_ChargeColor.rgb);

                float3 chargedColor = max(
                    min(chargeColor, mask.xxx),
                    finalColor
                );

                // original (If:37): |charge-0.5|<1e-5 -> preto; <0.5 -> normal; senão -> carregado
                if (abs(chargeValue - 0.5) < 0.00001)
                {
                    finalColor = 0;
                }
                else if (chargeValue > 0.5)
                {
                    finalColor = chargedColor;
                }

                // ALPHA / INVENCIBILIDADE

                float alpha = tex.a;

                if (abs(_Alpha - 1.0) < 0.00001)
                {
                    alpha = tex.a;
                }
                else if (_Alpha < 1.0)
                {
                    float blink = RoundEven(
                        (cos(T * 120.0) + 1.0) / 2.0
                    );

                    alpha *= blink;
                }

                // FLASH

                if (abs(_Flash - 0.5) < 0.00001)
                {
                    finalColor = 0;
                    alpha = 0;
                }
                else if (_Flash > 0.5)
                {
                    finalColor = _Flash.xxx;
                    alpha = tex.a;
                }

                // SAÍDA

                float3 outputColor = ToLinear(
                    saturate(finalColor)
                );

                outputColor *= i.color.rgb;
                alpha *= i.color.a;

                return float4(outputColor * alpha, alpha);
            }

            ENDHLSL
        }
    }

    Fallback "Sprites/Default"
}