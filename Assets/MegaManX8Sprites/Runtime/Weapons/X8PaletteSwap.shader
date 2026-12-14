// Port de Actors/charge_shader.tres (Godot) -> Unity.
// Troca de cores exata (tolerância 0.01 por canal) + flash + pulso de carga + alerta de cristal + piscar de invencibilidade.
// Cores marcadas [Gamma]: valores iguais aos do Godot (0..1 em sRGB), sem conversão automática.
Shader "X8/PaletteSwap"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)

        _Flash ("Flash (0 normal, 0.5 preto, 1 branco)", Range(0,1)) = 0
        _Charge ("Charge", Range(0,1)) = 0
        [Gamma] _ChargeColor ("Charge Color", Color) = (1,1,1,1)
        _Alert ("Alert", Float) = 0
        _Alpha ("Alpha (<1 = piscando)", Range(0,1)) = 1
        _Tolerance ("Tolerance", Float) = 0.01

        // cores de origem (as do sprite) - padrão: X
        [Gamma] _Main1 ("MainColor1", Color) = (0, 0.501961, 0.972549, 1)
        [Gamma] _Main2 ("MainColor2", Color) = (0, 0.25098, 0.941176, 1)
        [Gamma] _Main3 ("MainColor3", Color) = (0.12549, 0.188235, 0.501961, 1)
        [Gamma] _Main4 ("MainColor4", Color) = (0.470588, 0.847059, 0.941176, 1)
        [Gamma] _Main5 ("MainColor5", Color) = (0.313726, 0.627451, 0.941176, 1)
        [Gamma] _Main6 ("MainColor6", Color) = (0.0941176, 0.345098, 0.690196, 1)
        // cores de destino (R_MainColor)
        [Gamma] _R1 ("R_MainColor1", Color) = (0, 0.501961, 0.972549, 1)
        [Gamma] _R2 ("R_MainColor2", Color) = (0, 0.25098, 0.941176, 1)
        [Gamma] _R3 ("R_MainColor3", Color) = (0.12549, 0.188235, 0.501961, 1)
        [Gamma] _R4 ("R_MainColor4", Color) = (0.470588, 0.847059, 0.941176, 1)
        [Gamma] _R5 ("R_MainColor5", Color) = (0.313726, 0.627451, 0.941176, 1)
        [Gamma] _R6 ("R_MainColor6", Color) = (0.0941176, 0.345098, 0.690196, 1)

        [Gamma] _Crystal1 ("CrystalColor1", Color) = (0.909804, 1, 0.733333, 1)
        [Gamma] _Crystal2 ("CrystalColor2", Color) = (0.541176, 0.854902, 0.341176, 1)
        [Gamma] _Crystal3 ("CrystalColor3", Color) = (0.207843, 0.619608, 0.415686, 1)
        [Gamma] _RCrystal1 ("R_CrystalColor1", Color) = (0.941176, 0.941176, 0.941176, 1)
        [Gamma] _RCrystal2 ("R_CrystalColor2", Color) = (0.941176, 0.25098, 0.0627451, 1)
        [Gamma] _RCrystal3 ("R_CrystalColor3", Color) = (0.447059, 0.133333, 0.215686, 1)
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "PreviewType"="Plane" "CanUseSpriteAtlas"="True" }
        Cull Off
        Lighting Off
        ZWrite Off
        Blend One OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            #ifdef UNITY_COLORSPACE_GAMMA
                #define X8_TO_G(c) (c)
                #define X8_TO_L(c) (c)
            #else
                #define X8_TO_G(c) LinearToGammaSpace(c)
                #define X8_TO_L(c) GammaToLinearSpace(c)
            #endif

            sampler2D _MainTex;
            fixed4 _Color;
            float _Flash, _Charge, _Alert, _Alpha, _Tolerance;
            float4 _ChargeColor;
            float4 _Main1, _Main2, _Main3, _Main4, _Main5, _Main6;
            float4 _R1, _R2, _R3, _R4, _R5, _R6;
            float4 _Crystal1, _Crystal2, _Crystal3, _RCrystal1, _RCrystal2, _RCrystal3;

            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color * _Color;
                return o;
            }

            // replace(): se max(|col-key|) <= tol troca pela cor exata
            float3 Replace(float3 col, float3 key, float3 rep, float tol, out bool hit)
            {
                float3 d = abs(col - key);
                hit = max(d.x, max(d.y, d.z)) <= tol;
                return hit ? rep : col;
            }

            float4 frag(v2f i) : SV_Target
            {
                float4 tex = tex2D(_MainTex, i.uv);
                float3 col = X8_TO_G(tex.rgb);           // compara no espaço "gamma" (o mesmo dos valores do Godot)
                float tol = _Tolerance;
                float T = _Time.y;

                float alertMul = _Alert <= 0.0 ? 1.0 : (cos(T * 8.5) + 1.4) * (_Alert * 1.5);

                bool h;
                bool done = false;
                float3 r;

                r = Replace(col, _Crystal1.rgb, _RCrystal1.rgb * alertMul, tol, h); if (h && !done) { col = r; done = true; }
                if (!done) { r = Replace(col, _Crystal2.rgb, _RCrystal2.rgb * alertMul, tol, h); if (h) { col = r; done = true; } }
                if (!done) { r = Replace(col, _Crystal3.rgb, _RCrystal3.rgb * alertMul, tol, h); if (h) { col = r; done = true; } }
                if (!done) { r = Replace(col, _Main1.rgb, _R1.rgb, tol, h); if (h) { col = r; done = true; } }
                if (!done) { r = Replace(col, _Main2.rgb, _R2.rgb, tol, h); if (h) { col = r; done = true; } }
                if (!done) { r = Replace(col, _Main3.rgb, _R3.rgb, tol, h); if (h) { col = r; done = true; } }
                if (!done) { r = Replace(col, _Main4.rgb, _R4.rgb, tol, h); if (h) { col = r; done = true; } }
                if (!done) { r = Replace(col, _Main5.rgb, _R5.rgb, tol, h); if (h) { col = r; done = true; } }
                if (!done) { r = Replace(col, _Main6.rgb, _R6.rgb, tol, h); if (h) { col = r; done = true; } }

                // pulso de carga: pixels escuros pegam a cor da carga
                float chargePulse = step(0.8, abs(cos(T * 42.0))) * _Charge;
                if (chargePulse >= 0.5)
                {
                    float mask = dot(col, float3(1,1,1) / 3.0) < 0.3 ? 1.0 : 0.0;
                    col = max(min(_ChargeColor.rgb, mask.xxx), col);
                }

                float a = tex.a;
                if (_Alpha < 1.0) a = tex.a * floor((cos(T * 120.0) + 1.0) * 0.5 + 0.5);

                // flash: 0.5 = preto (alpha 0 como no Godot), >0.5 = branco
                if (_Flash > 0.55) { col = _Flash.xxx; a = tex.a; }
                else if (_Flash > 0.45) { col = 0; a = 0; }

                float3 outRgb = X8_TO_L(saturate(col)) * i.color.rgb;
                a *= i.color.a;
                return float4(outRgb * a, a);
            }
            ENDCG
        }
    }
    Fallback "Sprites/Default"
}
