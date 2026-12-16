using System;
using System.Collections.Generic;

/// <summary>Sinais globais usados pelas portas (Event.* do Godot) + o "GameManager.pause(source)".</summary>
public static class DoorEvents
{
    public static event Action DisableUnneededObjects;   // disable_unneeded_objects (limpe projéteis/inimigos longe)
    public static event Action TransitionStart;          // door_transition_start
    public static event Action TransitionEnd;            // door_transition_end
    public static event Action BossDoorOpen;             // boss_door_open (open_signal)
    public static event Action BossDoorClosed;           // boss_door_closed (signal_to_emit)
    public static event Action CameraFollowTarget;       // camera_follow_target
    public static event Action<float> Screenshake;       // screenshake (intensidade)

    public static void RaiseDisableUnneededObjects() => DisableUnneededObjects?.Invoke();
    public static void RaiseTransitionStart() => TransitionStart?.Invoke();
    public static void RaiseTransitionEnd() => TransitionEnd?.Invoke();
    public static void RaiseBossDoorOpen() => BossDoorOpen?.Invoke();
    public static void RaiseBossDoorClosed() => BossDoorClosed?.Invoke();
    public static void RaiseCameraFollowTarget() => CameraFollowTarget?.Invoke();
    public static void RaiseScreenshake(float amount) => Screenshake?.Invoke(amount);
}

/// <summary>
/// GameManager.pause/unpause("Door"). NÃO usa Time.timeScale (a porta e o jogador precisam continuar rodando).
/// Inimigos, projéteis, plataformas etc. devem checar GamePause.IsPaused no Update/FixedUpdate e não fazer nada.
/// </summary>
public static class GamePause
{
    static readonly HashSet<string> sources = new HashSet<string>();
    public static bool IsPaused => sources.Count > 0;
    public static event Action<bool> Changed;

    public static void Pause(string source) { if (sources.Add(source)) Changed?.Invoke(IsPaused); }
    public static void Unpause(string source) { if (sources.Remove(source)) Changed?.Invoke(IsPaused); }
    /// <summary>force_unpause do GameManager: limpa todas as fontes.</summary>
    public static void ForceUnpause() { if (sources.Count > 0) { sources.Clear(); Changed?.Invoke(false); } }
}

/// <summary>Implemente em moto/ride chaser que pode arrebentar a porta (velocidade horizontal > 325 px/s).</summary>
public interface IDoorCrasher
{
    float HorizontalSpeedPixels { get; }
    void OnDoorCrash();                  // destroy_bike: metade da velocidade, vida 0, ejeta o piloto, inverte direção...
}

/// <summary>Implemente no spawner do chefe para o ExplosionCloser só fechar a porta se ele estiver ativo.</summary>
public interface IBossSpawnerState { bool Active { get; } }
