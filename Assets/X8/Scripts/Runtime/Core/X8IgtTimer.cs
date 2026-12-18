using System.Collections.Generic;
using UnityEngine;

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
