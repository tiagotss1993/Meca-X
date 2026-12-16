using System.Collections;
using UnityEngine;

/// <summary>
/// Dona dos materiais do shader "X8/PaletteSwap" no player (Player.change_palette + charge/flash/alpha do Godot).
/// Coloque no objeto do player. Arraste o SpriteRenderer do corpo em "body" (e partes de armadura em "armor", se tiver).
/// </summary>
[DefaultExecutionOrder(50)]
public class X8PaletteRecolor : MonoBehaviour
{
    public Shader shader;                                // arraste X8PaletteSwap.shader (ou ele é buscado por nome)
    public SpriteRenderer body;
    public SpriteRenderer[] armor;

    [Header("Cores de origem do corpo (as do sprite do X)")]
    public Color[] bodySource = DefaultBodySource();
    [Header("Cores de origem da armadura (Armor_Material_Shader)")]
    public Color[] armorSource = DefaultArmorSource();
    [Tooltip("BodyColors do $Armor no Godot, usadas em R1..R3 da armadura quando o Buster está equipado (opcional, 3 cores).")]
    public Color[] busterArmorColors;

    [Header("Automático (lê o PlayerController2D)")]
    public bool autoDriveFromController = true;
    public PlayerController2D controller;
    public int chargeVisualLevel = 1;                    // nível mínimo para pulsar
    public bool blinkWhenInvulnerable = true;
    public Color superChargeColor = new Color(0.282353f, 0.533333f, 0.698039f, 1f);   // Charge.super_color (nível 3)

    Material bodyMat, armorMat;
    Color[] current = new Color[6];
    bool charging, blinking;
    Coroutine flashRoutine;

    static readonly int[] RIds = new int[6];
    static readonly int[] MainIds = new int[6];
    static readonly int[] CrystalIds = new int[3], RCrystalIds = new int[3];
    static readonly int FlashId = Shader.PropertyToID("_Flash"), ChargeId = Shader.PropertyToID("_Charge"),
        ChargeColorId = Shader.PropertyToID("_ChargeColor"), AlertId = Shader.PropertyToID("_Alert"), AlphaId = Shader.PropertyToID("_Alpha");

    static X8PaletteRecolor()
    {
        for (int i = 0; i < 6; i++) { RIds[i] = Shader.PropertyToID("_R" + (i + 1)); MainIds[i] = Shader.PropertyToID("_Main" + (i + 1)); }
        for (int i = 0; i < 3; i++) { CrystalIds[i] = Shader.PropertyToID("_Crystal" + (i + 1)); RCrystalIds[i] = Shader.PropertyToID("_RCrystal" + (i + 1)); }
    }

    public static Color[] DefaultBodySource() => new[]
    {
        new Color(0f, 0.501961f, 0.972549f), new Color(0f, 0.25098f, 0.941176f), new Color(0.12549f, 0.188235f, 0.501961f),
        new Color(0.470588f, 0.847059f, 0.941176f), new Color(0.313726f, 0.627451f, 0.941176f), new Color(0.0941176f, 0.345098f, 0.690196f)
    };

    public static Color[] DefaultArmorSource() => new[]
    {
        new Color(0.501961f, 0.501961f, 0.501961f), new Color(0.52549f, 0.345098f, 0.458824f), new Color(0.34902f, 0.211765f, 0.298039f),
        new Color(0.909804f, 0.878431f, 0.25098f), new Color(0.945098f, 0.6f, 0.27451f), new Color(0.670588f, 0.313726f, 0.266667f)
    };

    void Awake()
    {
        if (!shader) shader = Shader.Find("X8/PaletteSwapURP") ?? Shader.Find("X8/PaletteSwap");
        if (!controller) controller = GetComponent<PlayerController2D>();
        if (!shader) { Debug.LogError("X8PaletteRecolor: shader X8/PaletteSwap não encontrado."); enabled = false; return; }

        if (!body) { body = GetComponentInChildren<SpriteRenderer>(); Debug.LogWarning("X8PaletteRecolor: 'body' vazio, usando " + (body ? body.name : "NENHUM SpriteRenderer")); }
        if (body) { bodyMat = new Material(shader) { name = "X8_Body_Palette" }; ApplySources(bodyMat, bodySource); body.sharedMaterial = bodyMat; }
        if (armor != null && armor.Length > 0)
        {
            armorMat = new Material(shader) { name = "X8_Armor_Palette" };
            ApplySources(armorMat, armorSource);
            foreach (var r in armor) if (r) r.sharedMaterial = armorMat;
        }
        ResetPalette();
    }

    void OnEnable() { if (controller) controller.Damaged += OnDamaged; }
    void OnDisable() { if (controller) controller.Damaged -= OnDamaged; }
    void OnDamaged(float _) { Flash(0.05f); }          // character.flash() ao levar dano

    void OnDestroy()
    {
        if (bodyMat) Destroy(bodyMat);
        if (armorMat) Destroy(armorMat);
    }

    static void ApplySources(Material m, Color[] src)
    {
        for (int i = 0; i < 6 && i < src.Length; i++) { m.SetColor(MainIds[i], src[i]); m.SetColor(RIds[i], src[i]); }
    }

    void Update()
    {
        if (!autoDriveFromController || !controller) return;
        SetCharge(controller.ChargeLevel >= chargeVisualLevel);
        bool sup = controller.ChargeLevel >= 3;
        if (sup != superColorOn) { superColorOn = sup; ApplyChargeColor(); }
        // Damage._Interrupt: o piscar só começa DEPOIS do knockback (remove_invulnerability_shader no Setup)
        if (blinkWhenInvulnerable) SetBlink(controller.IsInvulnerable && controller.Current != PlayerController2D.State.Damage);
    }

    [ContextMenu("Testar: pintar de vermelho")]
    void DebugTest()
    {
        var c = new Color[6]; for (int i = 0; i < 6; i++) c[i] = Color.Lerp(Color.red, Color.black, i * 0.12f);
        SetPalette(c, true);
        Debug.Log("body=" + (body ? body.name : "null") + " mat=" + (body ? body.sharedMaterial.name : "-") + " shader=" + (body ? body.sharedMaterial.shader.name : "-"));
    }

    // ------------------------------------------------------------------ API
    /// <summary>Player.change_palette(new_colors, paint_armor). 6 cores (MainColor1..6 da arma).</summary>
    public void SetPalette(Color[] colors, bool paintArmor = true)
    {
        if (colors == null || colors.Length < 6) return;
        System.Array.Copy(colors, current, 6);
        if (bodyMat) for (int i = 0; i < 6; i++) bodyMat.SetColor(RIds[i], colors[i]);

        if (armorMat)
        {
            if (paintArmor)
            {   // só R_MainColor2 e R_MainColor3 mudam na armadura
                ApplySources(armorMat, armorSource);
                armorMat.SetColor(RIds[1], colors[1]);
                armorMat.SetColor(RIds[2], colors[2]);
            }
            else
            {
                ApplySources(armorMat, armorSource);
                if (busterArmorColors != null && busterArmorColors.Length >= 3)
                    for (int i = 0; i < 3; i++) armorMat.SetColor(RIds[i], busterArmorColors[i]);
            }
        }
    }

    /// <summary>Armor.change_colors: cores da família (Hermes/Icarus) = R_MainColor4..6 da armadura.</summary>
    public void SetArmorFamilyColors(Color[] c)
    {
        if (!armorMat || c == null || c.Length < 3) return;
        for (int i = 0; i < 3; i++) armorMat.SetColor(RIds[3 + i], c[i]);
    }

    /// <summary>Volta para as cores originais do X (Buster).</summary>
    public void ResetPalette() => SetPalette(bodySource, false);

    Color baseChargeColor = new Color(0f, 0.25098f, 0.941176f, 1f);   // Charge.color (MainColor2 do X)
    bool superColorOn;

    /// <summary>Cor do pulso de carga (a da arma atual). No nível 3 usa superChargeColor automaticamente.</summary>
    public void SetChargeColor(Color c) { baseChargeColor = c; ApplyChargeColor(); }

    void ApplyChargeColor()
    {
        Color c = superColorOn ? superChargeColor : baseChargeColor;
        if (bodyMat) bodyMat.SetColor(ChargeColorId, c);
        if (armorMat) armorMat.SetColor(ChargeColorId, c);
    }

    public void SetCharge(bool on)
    {
        if (on == charging) return;
        charging = on;
        float v = on ? 1f : 0f;
        if (bodyMat) bodyMat.SetFloat(ChargeId, v);
        if (armorMat) armorMat.SetFloat(ChargeId, v);
    }

    public void SetBlink(bool on)
    {
        if (on == blinking) return;
        blinking = on;
        float v = on ? 0f : 1f;     // _Alpha < 1 = pisca
        if (bodyMat) bodyMat.SetFloat(AlphaId, v);
        if (armorMat) armorMat.SetFloat(AlphaId, v);
    }

    public void SetAlert(float v)
    {
        if (bodyMat) bodyMat.SetFloat(AlertId, v);
        if (armorMat) armorMat.SetFloat(AlertId, v);
    }

    /// <summary>0 = normal, 0.5 = preto, 1 = branco.</summary>
    public void SetFlash(float v)
    {
        if (bodyMat) bodyMat.SetFloat(FlashId, v);
        if (armorMat) armorMat.SetFloat(FlashId, v);
    }

    /// <summary>Flash branco curto (Godot: Flash=1 por 0.01 s). Aumente a duração para ver melhor.</summary>
    public void Flash(float seconds = 0.05f)
    {
        if (flashRoutine != null) StopCoroutine(flashRoutine);
        flashRoutine = StartCoroutine(FlashRoutine(seconds));
    }

    IEnumerator FlashRoutine(float s)
    {
        SetFlash(1f);
        yield return new WaitForSeconds(s);
        SetFlash(0f);
        flashRoutine = null;
    }
}
