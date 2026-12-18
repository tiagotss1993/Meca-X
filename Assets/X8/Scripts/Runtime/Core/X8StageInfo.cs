using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Porte de StageInfo (resource): dados de intro de fase/chefe. Crie via Assets > Create > X8 > Stage Info.</summary>
[CreateAssetMenu(menuName = "X8/Stage Info", fileName = "StageInfo")]
public class X8StageInfo : ScriptableObject
{
    public string stageName;           // "Sunflower"
    public string bossName;
    public Sprite bossPortrait;
    public AudioClip bossIntroSong;
}
