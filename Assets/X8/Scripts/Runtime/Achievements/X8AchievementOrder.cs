using UnityEngine;

/// <summary>Lista ordenada de conquistas (AchievementOrder.tres). Salve como Resources/X8AchievementOrder.asset.</summary>
[CreateAssetMenu(menuName = "X8/Achievement Order", fileName = "X8AchievementOrder")]
public class X8AchievementOrder : ScriptableObject
{
    public X8Achievement[] order;
}
