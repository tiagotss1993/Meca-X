using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// Porte de AchievementManager.gd (autoload "Achievements"). Estática.
/// Uso: X8Achievements.Unlock("BEATINTRO");
/// Carrega Resources/X8AchievementOrder.asset (criado por Tools > X8 > Criar conquistas).
/// A UI (X8AchievementPopup) escuta o evento Unlocked.
/// </summary>
public static class X8Achievements
{
    public static List<X8Achievement> List = new List<X8Achievement>();
    public static event Action<X8Achievement> Unlocked;     // para o popup
    /// <summary>Troque para ligar na sua localização: X8Achievements.Translate = key => MinhaTraducao.Get(key);</summary>
    public static Func<string, string> Translate = key => key;

    static bool initialized, queuedSave;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Init()
    {
        if (initialized) return;
        initialized = true;
        var order = Resources.Load<X8AchievementOrder>("X8AchievementOrder");
        List = order ? order.order.Where(a => a && !a.disabled).ToList() : new List<X8Achievement>();
        Debug.Log("Achievements: Initialized " + List.Count + " achievements.");
    }

    public static bool IsUnlocked(string id) => X8Save.UnlockedAchievements.ContainsKey(id);
    public static string GetDate(string id) => X8Save.UnlockedAchievements.TryGetValue(id, out var d) ? d : "locked";

    public static void Unlock(string id)
    {
        Init();
        var a = List.FirstOrDefault(x => x.Id == id);
        if (a == null) { Debug.LogError("Achievements: No achievement found with id " + id); return; }
        if (!IsUnlocked(id))
        {
            if (!X8GameManager.IsCheating())
                X8Save.UnlockedAchievements[id] = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            Unlocked?.Invoke(a);
        }
        else Debug.Log("Achievements: Trying to unlock unlocked achievement " + id);
        QueueSave();
    }

    static void QueueSave()
    {
        if (queuedSave) return;
        queuedSave = true;
        X8Tools.Timer(X8GameManager.Instance, 0f, () => { queuedSave = false; X8Save.Save(); }, true);
    }

    public static void ResetAll() { X8Save.UnlockedAchievements.Clear(); X8Save.Save(); }
    public static List<X8Achievement> GetUnlockedList() =>
        List.Where(a => a.Unlocked).OrderByDescending(a => a.Date, StringComparer.Ordinal).ToList();   // mais recentes primeiro
    public static List<X8Achievement> GetLockedList() => List.Where(a => !a.Unlocked).ToList();
    public static bool GotAll() => GetLockedList().Count == 0;
}

/// <summary>Porte de AchievementUnlocker.gd: componente com a conquista arrastada; chame FireAchievement() (UnityEvent, animação...).</summary>
public class X8AchievementUnlocker : MonoBehaviour
{
    public X8Achievement achievement;
    public void FireAchievement() { if (achievement) X8Achievements.Unlock(achievement.Id); }
}
