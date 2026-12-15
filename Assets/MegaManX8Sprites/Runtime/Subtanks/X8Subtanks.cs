using System;
using UnityEngine;

/// <summary>
/// Estado global dos Sub Tanks (GameManager.collectibles + GlobalVariables + equip_subtanks do Godot).
/// Salvo em PlayerPrefs (a vida de cada tanque: "x8_tank_&lt;id&gt;"; os colecionáveis ficam no X8Collectibles).
/// </summary>
public static class X8Subtanks
{
    public static readonly string[] AllIds = { "subtank_sunflower", "subtank_rooster", "subtank_trilobyte", "subtank_yeti" };
    const string EquipKey = "x8_equip_subtanks";

    /// <summary>Alguém quer colocar vida nos tanques (pickup de vida com a vida cheia, Event add_to_subtank).</summary>
    public static event Action<float, bool> AddRequested;
    /// <summary>Vida de um tanque foi gasta (Event subtank_health_restore): o LifeSteal usa para diminuir a vida "curável".</summary>
    public static event Action HealthRestored;
    /// <summary>Um tanque foi ativado (Event added_subtank).</summary>
    public static event Action Added;
    /// <summary>Achievements.unlock("COLLECTALLSUBTANKS").</summary>
    public static event Action AllCollected;

    /// <summary>armor_setup/subtank_enabler: liga/desliga os tanques (GameManager.equip_subtanks).</summary>
    public static bool EquipSubtanks
    {
        get { return PlayerPrefs.GetInt(EquipKey, 1) == 1; }
        set { PlayerPrefs.SetInt(EquipKey, value ? 1 : 0); PlayerPrefs.Save(); }
    }

    public static bool IsSubtank(string name) => name != null && name.Contains("tank");

    /// <summary>get_subtank_count() do subtank_enabler (o "xN" do menu).</summary>
    public static int Count()
    {
        int n = 0;
        foreach (var id in AllIds) if (X8Collectibles.Has(id)) n++;
        return n;
    }

    public static int GetSavedHealth(string id) => PlayerPrefs.GetInt("x8_tank_" + id, 0);
    public static void SetSavedHealth(string id, int v) { PlayerPrefs.SetInt("x8_tank_" + id, Mathf.Max(0, v)); }

    /// <summary>Event.emit_signal("add_to_subtank", amount, played_sound). Chame de qualquer pickup de vida quando o jogador está com a vida cheia.</summary>
    public static void AddToSubtank(float amount, bool alreadyPlayedSound = false) => AddRequested?.Invoke(amount, alreadyPlayedSound);

    internal static void RaiseHealthRestored() => HealthRestored?.Invoke();
    internal static void RaiseAdded() => Added?.Invoke();

    /// <summary>Soma de tanques; chamado depois de pegar um tanque (SubTank.achievement_check).</summary>
    public static void CheckAchievement()
    {
        if (Count() >= AllIds.Length) AllCollected?.Invoke(); else PlayerPrefs.Save();
    }

    /// <summary>PitchBlackEnergizerTurnOff.fill_unlocked_subtanks: enche os tanques que você já tem.</summary>
    public static void FillUnlocked(int capacity = 24)
    {
        foreach (var id in AllIds) if (X8Collectibles.Has(id)) SetSavedHealth(id, capacity);
        PlayerPrefs.Save();
    }

    /// <summary>Debug: pega os 4 tanques.</summary>
    public static void DebugAddAll()
    {
        foreach (var id in AllIds) { X8Collectibles.Add(id); SetSavedHealth(id, 0); }
    }
}
