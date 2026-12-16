using System.Collections.Generic;
using UnityEngine;

/// <summary>Porte de IGT.gd (in-game time por seção) + IGTimer.gd (componente).</summary>
public static class X8Igt
{
    public const int Sections = 13;
    public static readonly Dictionary<string, float> Times = new Dictionary<string, float>();

    public static void Reset() => Times.Clear();

    public static void Add(string section, float dt)
    {
        // Godot: a primeira chamada de uma seção só registra 0 (comportamento original mantido)
        if (Times.ContainsKey(section)) Times[section] += dt; else Times[section] = 0f;
    }

    public static bool ClockedAllStages => Times.Count == Sections;

    public static float Total { get { float t = 0; foreach (var v in Times.Values) t += v; return t; } }
}

/// <summary>Coloque em cada fase/seção. Para ao derrotar Seraph Lumine.</summary>
public class X8IgtTimer : MonoBehaviour
{
    public string section = "section_name";
    bool running = true;

    void OnEnable() { running = true; X8GameEvents.BeatSeraphLumine += Stop; }
    void OnDisable() { X8GameEvents.BeatSeraphLumine -= Stop; }
    void FixedUpdate() { if (running && !GamePause.IsPaused) X8Igt.Add(section, Time.fixedDeltaTime); }
    void Stop() => running = false;
}
