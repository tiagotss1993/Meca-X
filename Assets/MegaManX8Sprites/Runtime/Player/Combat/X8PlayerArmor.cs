using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Efeitos de cada peça de armadura (Player.gd equip_*_parts + is_full_armor + Armor.gd lógica).
/// Peças: hermes_head/body/arms/legs, icarus_head/body/arms/legs. Chame Equip("hermes_body") ao coletar (Event "collected").
///
///   Cabeça  Hermes: carga 45% mais rápida; desliga JumpDamage.          Icarus: carga normal; liga JumpDamage.
///   Corpo   Hermes: -33% dano, knockback normal, liga LifeSteal.         Icarus: -50% dano, SEM knockback, desliga LifeSteal.
///   Braços  Hermes: tiro triplo (Hermes Buster), munição regular infinita.  Icarus: laser (Icarus Buster), carregado infinito.
///           (os dois ligam o canhão "upgraded": nível 3 de carga)
///   Pernas  Hermes: dash fantasma (invulnerável 0.475 s), 0 pulos extras, 1 dash no ar (começa com 2).
///           Icarus: pulo duplo (2 pulos extras), 2 dashes no ar, dash 0.55 s sem invulnerabilidade.
/// Arraste os prefabs de tiro do Buster Hermes/Icarus (nivel 0..3) em hermesShots / icarusShots.
/// </summary>
public class X8PlayerArmor : MonoBehaviour
{
    public PlayerController2D player;
    public X8LifeSteal lifeSteal;
    public X8JumpDamage jumpDamage;
    public X8PaletteRecolor recolor;
    public Projectile[] hermesShots;                     // tiro triplo (opcional)
    public Projectile[] icarusShots;                     // laser (opcional)

    [Header("Cores da família (R_MainColor4..6 da armadura)")]
    public Color[] hermesColors = new Color[3];
    public Color[] icarusColors = new Color[3];
    public Color[] neutralColors = new Color[3];

    public readonly List<string> currentArmor = new List<string> { "no_head", "no_body", "no_arms", "no_legs" };
    public string lastArmorCollected = "nothing";

    public event Action<string> Equipped;                // equipped_armor (nome da peça)

    Projectile[] originalShots;

    void Awake()
    {
        if (!player) player = GetComponent<PlayerController2D>();
        if (!lifeSteal) lifeSteal = GetComponent<X8LifeSteal>();
        if (!jumpDamage) jumpDamage = GetComponent<X8JumpDamage>();
        if (!recolor) recolor = GetComponent<X8PaletteRecolor>();
        originalShots = player.shotPrefabs;
    }

    public static bool IsArmorPart(string c) => c != null && (c.Contains("icarus") || c.Contains("hermes"));

    /// <summary>Player.equip_parts(collectible) para peças de armadura.</summary>
    public bool Equip(string collectible)
    {
        if (!IsArmorPart(collectible)) return false;
        string location = collectible.Replace("icarus_", "").Replace("hermes_", "");   // head/body/arms/legs
        lastArmorCollected = location;

        for (int i = 0; i < currentArmor.Count; i++)
            if (currentArmor[i].Contains(location)) { currentArmor.RemoveAt(i); break; }
        currentArmor.Add(collectible);

        switch (collectible)
        {
            case "hermes_head": player.chargeTimeReduction = 0.45f; if (jumpDamage) jumpDamage.Deactivate(); break;
            case "icarus_head": player.chargeTimeReduction = 0f; if (jumpDamage) jumpDamage.Activate(); break;

            case "hermes_body":
                player.damageReduction = 33f; player.preventKnockbacks = false;
                if (lifeSteal) lifeSteal.Activate();
                break;
            case "icarus_body":
                player.damageReduction = 50f; player.preventKnockbacks = true;
                if (lifeSteal) lifeSteal.Deactivate();
                break;

            case "hermes_arms":
                player.upgradedCannon = true;
                if (hermesShots != null && hermesShots.Length > 0) player.shotPrefabs = hermesShots;
                break;
            case "icarus_arms":
                player.upgradedCannon = true;
                if (icarusShots != null && icarusShots.Length > 0) player.shotPrefabs = icarusShots;
                break;

            case "hermes_legs":
                player.dashInvulnerability = 0.475f;
                player.SetAirLimits(0, 1, 2);
                break;
            case "icarus_legs":
                player.dashInvulnerability = 0f;
                player.dashDuration = 0.55f;
                player.SetAirLimits(2, 2);
                break;
        }

        ApplyFamilyColors();
        Equipped?.Invoke(collectible);
        return true;
    }

    /// <summary>"hermes", "icarus" ou "no_armor" (Player.is_full_armor).</summary>
    public string FullArmor()
    {
        int set = 0;
        foreach (var p in currentArmor) { if (p.Contains("hermes")) set++; else if (p.Contains("icarus")) set--; }
        return set == 4 ? "hermes" : set == -4 ? "icarus" : "no_armor";
    }

    public bool IsUsingFullSet() => FullArmor() != "no_armor";

    /// <summary>Armor.apply_family_color: o conjunto completo pinta TODAS as peças com a família; senão cada peça usa a sua.</summary>
    void ApplyFamilyColors()
    {
        if (!recolor) return;
        string full = FullArmor();
        Color[] c = full == "hermes" ? hermesColors : full == "icarus" ? icarusColors : null;
        if (c != null) { recolor.SetArmorFamilyColors(c); return; }
        string last = currentArmor.Count > 0 ? currentArmor[currentArmor.Count - 1] : "";
        recolor.SetArmorFamilyColors(last.Contains("hermes") ? hermesColors : last.Contains("icarus") ? icarusColors : neutralColors);
    }

    /// <summary>Volta tudo ao X sem armadura (novo jogo / debug).</summary>
    public void ClearAll()
    {
        currentArmor.Clear();
        currentArmor.AddRange(new[] { "no_head", "no_body", "no_arms", "no_legs" });
        player.chargeTimeReduction = 0f; player.damageReduction = 0f; player.preventKnockbacks = false;
        player.upgradedCannon = false; player.dashInvulnerability = 0f;
        player.SetAirLimits(0, 1);
        if (originalShots != null) player.shotPrefabs = originalShots;
        if (lifeSteal) lifeSteal.Deactivate();
        if (jumpDamage) jumpDamage.Deactivate();
    }
}
