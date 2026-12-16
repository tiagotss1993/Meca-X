using UnityEngine;

/// <summary>Porte de Achievement.gd (Resource). O id é o NOME do asset (igual ao nome do .tres). Estado (desbloqueado/data) fica em X8Achievements.</summary>
[CreateAssetMenu(menuName = "X8/Achievement", fileName = "NOVACONQUISTA")]
public class X8Achievement : ScriptableObject
{
    public Sprite icon;
    public string location;
    public bool disabled;

    public string Id => name;
    public string Title => X8Achievements.Translate(Id + "_TITLE");
    public string Description => X8Achievements.Translate(Id + "_DISC");
    public bool Unlocked => X8Achievements.IsUnlocked(Id);
    public string Date => X8Achievements.GetDate(Id);
}
