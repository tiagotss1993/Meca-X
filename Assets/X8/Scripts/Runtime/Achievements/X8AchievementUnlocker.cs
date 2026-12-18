using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>Porte de AchievementUnlocker.gd: componente com a conquista arrastada; chame FireAchievement() (UnityEvent, animação...).</summary>
public class X8AchievementUnlocker : MonoBehaviour
{
    public X8Achievement achievement;
    public void FireAchievement() { if (achievement) X8Achievements.Unlock(achievement.Id); }
}
