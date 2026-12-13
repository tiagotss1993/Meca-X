using System;

/// <summary>Contrato mínimo para um inimigo poder ser gerenciado pelo EnemyRespawner.</summary>
public interface IRespawnable
{
    bool IsAlive { get; }
    bool SpawnAtStart { get; }      // true: só nasce quando o respawner chamar SpawnStarters (spawn_at_start no Godot)
    event Action Died;
}
