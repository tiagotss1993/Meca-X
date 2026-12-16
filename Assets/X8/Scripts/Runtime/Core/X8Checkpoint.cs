using UnityEngine;

/// <summary>Porte de CheckpointSettings.gd. Posição em unidades Unity (y para cima).</summary>
[System.Serializable]
public class X8Checkpoint
{
    public int id = -1;
    public Vector2 respawnPosition;
    public int characterDirection = 1;
    /// <summary>Nome do objeto da última porta (substitui o NodePath). Precisa ter um método/Door2D com ReachedCheckpoint.</summary>
    public string lastDoorName;
}
