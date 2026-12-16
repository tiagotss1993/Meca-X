using System;

/// <summary>Sinais do jogador/fase usados pelo beam de entrada e saída (Event.* do Godot).</summary>
public static class PlayerEvents
{
    public static event Action XAppear;               // x_appear: trovão da armadura (Armor.flash_family_colors)
    public static event Action GameplayStart;         // gameplay_start: o jogo começa de verdade
    public static event Action StageClear;            // stage_clear: dispara o PlayerFinish
    public static event Action PlayStageClearMusic;   // play_stage_clear_music
    public static event Action LevelEnded;            // GameManager.end_level()
    public static event Action HitEnemy;              // hit_enemy (tiro/golpe acertou)
    public static event Action ChargeHitEnemy;        // charge_hit_enemy
    public static event Action<object> EnemyKill;     // enemy_kill
    public static event Action XDrive;                // xdrive: cura toda a vida "curável" de uma vez
    public static event Action<float> CollectedHealth;// player.collected_health (pickup de vida)
    public static event Action PlayerDeath;           // player_death: começou a morte
    public static event Action DeathFinished;         // GameManager.on_death(): 5 s depois (recarregar fase / respawn)
    public static event Action DisableVictoryEnding;  // disable_victory_ending: pula a pose de vitória

    public static void RaiseXAppear() => XAppear?.Invoke();
    public static void RaiseGameplayStart() => GameplayStart?.Invoke();
    public static void RaiseStageClear() => StageClear?.Invoke();
    public static void RaisePlayStageClearMusic() => PlayStageClearMusic?.Invoke();
    public static void RaiseLevelEnded() => LevelEnded?.Invoke();
    public static void RaiseHitEnemy() => HitEnemy?.Invoke();
    public static void RaiseChargeHitEnemy() => ChargeHitEnemy?.Invoke();
    public static void RaiseEnemyKill(object enemy = null) => EnemyKill?.Invoke(enemy);
    public static void RaiseXDrive() => XDrive?.Invoke();
    public static void RaiseCollectedHealth(float amount) => CollectedHealth?.Invoke(amount);
    public static void RaisePlayerDeath() => PlayerDeath?.Invoke();
    public static void RaiseDeathFinished() => DeathFinished?.Invoke();
    public static void RaiseDisableVictoryEnding() => DisableVictoryEnding?.Invoke();
}
