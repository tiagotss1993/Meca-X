using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Porte de Savefile.gd. Salva em PlayerPrefs ("x8_save") como JSON.
/// Guarda: collectibles (corações, tanques, armaduras), variáveis globais (vidas, chefes), configs, teclas, conquistas.
/// Sub Tanks continuam em PlayerPrefs próprios (x8_tank_*), ver X8Subtanks.
/// </summary>
public static class X8Save
{
    public const string Key = "x8_save";
    public const float SaveVersion = 0.4f;

    [Serializable] public class Entry { public string k; public string t; public string v; }   // t: i,f,b,s
    [Serializable] public class Data
    {
        public float version = SaveVersion;
        public List<string> collectibles = new List<string>();
        public List<Entry> variables = new List<Entry>();
        public List<Entry> configs = new List<Entry>();
        public List<Entry> keys = new List<Entry>();        // rebinds: k = ação, v = tecla
        public List<Entry> achievements = new List<Entry>();      // k = id, v = data
    }

    public static Data Current = new Data();
    public static event Action Loaded, Saved;

    /// <summary>Configurações do jogo (Configurations.gd): Fullscreen, volumes etc.</summary>
    public static readonly Dictionary<string, object> Configs = new Dictionary<string, object>();
    public static readonly Dictionary<string, string> ModifiedKeys = new Dictionary<string, string>();
    public static readonly Dictionary<string, string> UnlockedAchievements = new Dictionary<string, string>();   // id -> data

    // ------------------------------------------------------------------ salvar
    public static void Save()
    {
        SetAllData();
        WriteToPrefs();
        Saved?.Invoke();
    }

    static void SetAllData()
    {
        Current.version = SaveVersion;
        Current.collectibles = new List<string>(X8GameManager.Collectibles);
        Current.variables = ToEntries(X8GlobalVariables.Variables);
        Current.configs = ToEntries(Configs);
        Current.keys = new List<Entry>();
        foreach (var kv in ModifiedKeys) Current.keys.Add(new Entry { k = kv.Key, t = "s", v = kv.Value });
        Current.achievements = new List<Entry>();
        foreach (var kv in UnlockedAchievements) Current.achievements.Add(new Entry { k = kv.Key, t = "s", v = kv.Value });
    }

    static void WriteToPrefs()
    {
        PlayerPrefs.SetString(Key, JsonUtility.ToJson(Current));
        PlayerPrefs.Save();
    }

    // ------------------------------------------------------------------ carregar
    public static void LoadSave()
    {
        Debug.Log("Save: Loading...");
        if (!PlayerPrefs.HasKey(Key)) ClearSave();
        else
        {
            try { Current = JsonUtility.FromJson<Data>(PlayerPrefs.GetString(Key)); }
            catch { Current = null; }
        }
        ApplyData();
    }

    public static void ClearSave()
    {
        Debug.Log("Save: Creating new savefile");
        Current = new Data();
        WriteToPrefs();
    }

    static void ApplyData()
    {
        if (Current != null && Mathf.Approximately(Current.version, SaveVersion))
        {
            X8GameManager.Collectibles.Clear();
            X8GameManager.Collectibles.AddRange(Current.collectibles);
            X8GlobalVariables.LoadVariables(FromEntries(Current.variables));
            Configs.Clear(); foreach (var kv in FromEntries(Current.configs)) Configs[kv.Key] = kv.Value;
            ModifiedKeys.Clear(); foreach (var e in Current.keys) ModifiedKeys[e.k] = e.v;
            UnlockedAchievements.Clear(); foreach (var a in Current.achievements) UnlockedAchievements[a.k] = a.v;
            X8Configurations.ApplyAll();
            Loaded?.Invoke();
        }
        else
        {
            Debug.Log("Old or corrupt savedata. Creating new one...");
            ClearSave();
            ApplyData();
        }
    }

    // ------------------------------------------------------------------ limpar partes
    public static void ClearGameData()
    {
        SetAllData();
        Current.collectibles = new List<string>();
        Current.variables = new List<Entry>();
        ApplyData();
        X8Igt.Reset();
        WriteToPrefs();
    }

    public static void ClearKeybinds() { SetAllData(); Current.keys = new List<Entry>(); ApplyData(); WriteToPrefs(); }
    public static void ClearOptions() { SetAllData(); Current.configs = new List<Entry>(); ApplyData(); WriteToPrefs(); }

    // ------------------------------------------------------------------ conversões
    static List<Entry> ToEntries(Dictionary<string, object> d)
    {
        var l = new List<Entry>();
        foreach (var kv in d)
        {
            var e = new Entry { k = kv.Key };
            switch (kv.Value)
            {
                case int i: e.t = "i"; e.v = i.ToString(); break;
                case float f: e.t = "f"; e.v = f.ToString(System.Globalization.CultureInfo.InvariantCulture); break;
                case double db: e.t = "f"; e.v = db.ToString(System.Globalization.CultureInfo.InvariantCulture); break;
                case bool b: e.t = "b"; e.v = b ? "1" : "0"; break;
                default: e.t = "s"; e.v = kv.Value?.ToString() ?? ""; break;
            }
            l.Add(e);
        }
        return l;
    }

    static Dictionary<string, object> FromEntries(List<Entry> l)
    {
        var d = new Dictionary<string, object>();
        if (l == null) return d;
        var inv = System.Globalization.CultureInfo.InvariantCulture;
        foreach (var e in l)
        {
            switch (e.t)
            {
                case "i": d[e.k] = int.Parse(e.v); break;
                case "f": d[e.k] = float.Parse(e.v, inv); break;
                case "b": d[e.k] = e.v == "1"; break;
                default: d[e.k] = e.v; break;
            }
        }
        return d;
    }

    // ------------------------------------------------------------------ atalhos de config
    public static T GetConfig<T>(string key, T def) => Configs.TryGetValue(key, out var v) && v is T t ? t : def;
    public static void SetConfig(string key, object value) => Configs[key] = value;
}
