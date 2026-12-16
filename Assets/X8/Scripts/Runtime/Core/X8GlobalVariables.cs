using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Porte de GlobalVariables.gd: dicionário de variáveis persistentes (vidas, chefes derrotados...).
/// Valores aceitos: int, float, bool, string. Persistido por X8Save.
/// </summary>
public static class X8GlobalVariables
{
    public static bool Debug;
    public static readonly Dictionary<string, object> Variables = new Dictionary<string, object>();
    public static event Action<string> ValueChanged;

    public static void Set(string key, object value)
    {
        if (Debug) UnityEngine.Debug.Log($"GlobalVariables: Setting {key} to {value}");
        Variables[key] = value;
        ValueChanged?.Invoke(key);
    }

    public static void Add(string key, float value)
    {
        if (!Exists(key)) Variables[key] = value;
        else Variables[key] = GetFloat(key) + value;
        ValueChanged?.Invoke(key);
    }

    public static void Erase(string key) { Variables.Remove(key); }
    public static bool Exists(string key) => Variables.ContainsKey(key);
    public static object Get(string key) => Variables.TryGetValue(key, out var v) ? v : null;

    public static int GetInt(string key, int def = 0) => Exists(key) ? Convert.ToInt32(Variables[key]) : def;
    public static float GetFloat(string key, float def = 0f) => Exists(key) ? Convert.ToSingle(Variables[key]) : def;
    public static bool GetBool(string key, bool def = false) => Exists(key) ? Convert.ToBoolean(Variables[key]) : def;

    public static void LoadVariables(Dictionary<string, object> newVars)
    {
        if (newVars == null) { Variables.Clear(); return; }
        foreach (var kv in newVars) Variables[kv.Key] = kv.Value;
        foreach (var k in new List<string>(Variables.Keys)) ValueChanged?.Invoke(k);
    }
}
