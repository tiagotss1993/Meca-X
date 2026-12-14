using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Lista de colecionáveis salvos (GameManager.collectibles + Savefile do Godot), aqui em PlayerPrefs.
/// Corações têm "life_up" no nome: life_up_panda, _yeti, _manowar, _rooster, _trilobyte, _mantis, _antonion, _sunflower.
/// Troque Save/Load pelo seu sistema de save se tiver um.
/// </summary>
public static class X8Collectibles
{
    public static readonly string[] AllHearts =
    {
        "life_up_panda", "life_up_yeti", "life_up_manowar", "life_up_rooster",
        "life_up_trilobyte", "life_up_mantis", "life_up_antonion", "life_up_sunflower"
    };

    const string Key = "x8_collectibles";
    const string EquipKey = "x8_equip_hearts";
    static List<string> items;

    public static event Action AllHeartsCollected;      // Achievements.unlock("COLLECTALLHEARTS")
    public static event Action<string> Added;

    static List<string> Items
    {
        get
        {
            if (items == null)
            {
                string raw = PlayerPrefs.GetString(Key, "");
                items = new List<string>(raw.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries));
            }
            return items;
        }
    }

    static void Save()
    {
        PlayerPrefs.SetString(Key, string.Join(",", Items));
        PlayerPrefs.Save();
    }

    /// <summary>armor_setup/heart_enabler: liga/desliga os corações na seleção de armadura (GameManager.equip_hearts).</summary>
    public static bool EquipHearts
    {
        get { return PlayerPrefs.GetInt(EquipKey, 1) == 1; }
        set { PlayerPrefs.SetInt(EquipKey, value ? 1 : 0); PlayerPrefs.Save(); }
    }

    public static bool IsHeart(string name) => name != null && name.Contains("life_up");
    public static bool Has(string name) => Items.Contains(name);

    public static int HeartCount()                       // get_heart_count() do heart_enabler (o "xN" do menu)
    {
        int n = 0;
        foreach (var c in Items) if (IsHeart(c)) n++;
        return n;
    }

    /// <summary>add_collectible_to_savedata: se já existe, move para o fim da lista.</summary>
    public static void Add(string name)
    {
        Items.Remove(name);
        Items.Add(name);
        Save();
        Added?.Invoke(name);
        if (IsHeart(name) && HeartCount() == 8) AllHeartsCollected?.Invoke();   // achievement_check
    }

    public static void Remove(string name) { if (Items.Remove(name)) Save(); }
    public static void Clear() { Items.Clear(); Save(); }

    /// <summary>
    /// GameManager.add_collectibles_to_player: chame uma vez quando o jogador nasce na fase.
    /// Cada coração salvo (com EquipHearts ligado) dá +2 de vida máxima e recupera 2.
    /// </summary>
    public static void ApplyHeartsToPlayer(PlayerController2D player)
    {
        if (player == null || !EquipHearts) return;
        foreach (var c in Items)
        {
            if (!IsHeart(c)) continue;
            player.AddMaxHealth(2f);
            player.Heal(2f);
        }
    }

    // ---- Debugger.gd: botões "add heart" / "remove all hearts"
    public static void DebugAddAllHearts(PlayerController2D player)
    {
        foreach (var h in AllHearts)
        {
            if (Has(h)) continue;
            Add(h);
            if (player != null) player.AddMaxHealth(2f);
        }
    }

    public static void DebugRemoveAllHearts(PlayerController2D player)
    {
        foreach (var h in AllHearts)
        {
            if (!Has(h)) continue;
            Remove(h);
            if (player != null) player.AddMaxHealth(-2f);
        }
    }
}
