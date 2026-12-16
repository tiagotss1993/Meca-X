using System;
using UnityEngine;

/// <summary>
/// Porte do autoload "Configurations" (que no Godot é uma 2ª instância de GlobalVariables.gd).
/// Chaves usadas no original: Fullscreen, Vsync, FPS, CRT, ShowDebug, ShowAchievements, SkipDialog,
/// VileRespawn, DashCommand, ChargeFadeOut, Language, "&lt;Bus&gt;Volume", tamanho da janela.
/// Persistido por X8Save (X8Save.Configs).
/// </summary>
public static class X8Configurations
{
    public static event Action<string> ValueChanged;

    public static object Get(string key) => X8Save.Configs.TryGetValue(key, out var v) ? v : null;
    public static bool GetBool(string key, bool def = false) => X8Save.Configs.TryGetValue(key, out var v) ? Convert.ToBoolean(v) : def;
    public static float GetFloat(string key, float def = 0f) => X8Save.Configs.TryGetValue(key, out var v) ? Convert.ToSingle(v) : def;
    public static int GetInt(string key, int def = 0) => X8Save.Configs.TryGetValue(key, out var v) ? Convert.ToInt32(v) : def;
    public static string GetString(string key, string def = "") => X8Save.Configs.TryGetValue(key, out var v) ? v.ToString() : def;
    public static bool Exists(string key) => X8Save.Configs.ContainsKey(key);

    public static void Set(string key, object value)
    {
        X8Save.Configs[key] = value;
        Apply(key);
        ValueChanged?.Invoke(key);
    }

    /// <summary>Aplica configurações que têm efeito direto no motor. Chamado também depois de carregar o save.</summary>
    public static void Apply(string key)
    {
        switch (key)
        {
            case "Fullscreen": Screen.fullScreen = GetBool(key); break;
            case "Vsync": QualitySettings.vSyncCount = GetBool(key) ? 1 : 0; break;
            case "FPS": if (!GetBool("Vsync")) Application.targetFrameRate = GetBool(key) ? 60 : -1; break;
        }
    }

    public static void ApplyAll() { foreach (var k in new System.Collections.Generic.List<string>(X8Save.Configs.Keys)) Apply(k); }

    /// <summary>Volume (0..1) de um "bus" lógico: Music, SFX, Voice... Use em um AudioMixer ou nos seus players de áudio.</summary>
    public static float GetVolume(string bus) => Exists(bus + "Volume") ? GetFloat(bus + "Volume") : 1f;
    public static void SetVolume(string bus, float v) => Set(bus + "Volume", Mathf.Clamp01(v));
}
