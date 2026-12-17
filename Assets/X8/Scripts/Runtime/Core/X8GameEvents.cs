using System;
using UnityEngine;

/// <summary>
/// Barramento de eventos globais (parte NÃO-jogador do Event.gd). Os do jogador estão em PlayerEvents,
/// HUD em X8HudEvents, portas em DoorEvents, sub tanks em X8Subtanks.
/// Para disparar: X8GameEvents.StageStart?.Invoke();  Para ouvir: X8GameEvents.StageStart += Metodo;
/// Lembre de remover o handler em OnDisable.
/// </summary>
public static class X8GameEvents
{
    // fluxo
    public static event Action StageStart, StageClear, GameplayStart, GameOver, IntroX, XAppear;
    public static event Action FadeOut, FinalFadeOut;
    public static event Action Pause, Unpause, PauseMenuOpened, PauseMenuClosed, UpdateOptions;
    public static event Action CutsceneStart, EndCutsceneStart, CutsceneOver;
    public static event Action NoahsParkCutsceneStart, NoahsParkCutsceneEnd;
    public static event Action<X8Checkpoint> ReachedCheckpoint, MovedPlayerToCheckpoint;
    public static event Action<string, string[]> WeaponGet;

    // música
    public static event Action PlayStageSong, PlayBossMusic, PlayAngryBossMusic, PlayStageClearMusic, PlayMinibossMusic;
    public static event Action NormalMusicVolume, HalfMusicVolume;

    // chefes / portas
    public static event Action BossDoorOpen, BossDoorClosed, BossDoorExploded, BossCutsceneStart;
    public static event Action VileDoorOpen, VileDoorClosed, VileDoorExploded, VileCutsceneStart, VileDefeated;
    public static event Action<GameObject> BossStart, BossHealthAppear;
    public static event Action BossHealthHide, BossDeathScreenFlash;
    public static event Action<string> GatewayCrystalGet, GatewayBossSpawned, GatewayBossDefeated;
    public static event Action GatewayLockCapsules, GatewayUnlockCapsules, GatewayFinalSection;
    public static event Action LumineDeath, LumineWentSeraph, LumineDesperation, BeatSeraphLumine;

    // câmera
    public static event Action<float> Screenshake;
    public static event Action<GameObject> NewCameraFocus;
    public static event Action<Vector2, float> CameraOffset;      // (offset em unidades, duração)
    public static event Action CameraFollowTarget, CameraMovementConcluded, NewCameraLimits;

    // diversos
    public static event Action Gigacrash, XDrive;
    public static event Action CapsuleOpen, CapsuleDialogueEnd, StageTeleport, StageTeleportEnd, StageRotate, StageRotateEnd, DisableUnneededObjects;
    public static event Action DoorTransitionStart, DoorTransitionEnd;
    public static event Action<string> Collected, CharacterTalking, StoppedTalking, GotRankS;
    public static event Action DialogStarted, DialogConcluded;
    public static event Action Alarm, Darkness, TurnOffAlarm, TurnOffDarkness;
    public static event Action<GameObject> Respawned;
    public static event Action ShowWarning, WarningDone, ShowReady, ReadyDone;

    // ---- emissores (eventos C# só podem ser disparados de dentro da classe) ----
    public static void EmitStageStart() => StageStart?.Invoke();
    public static void EmitStageClear() => StageClear?.Invoke();
    public static void EmitGameplayStart() => GameplayStart?.Invoke();
    public static void EmitGameOver() => GameOver?.Invoke();
    public static void EmitIntroX() => IntroX?.Invoke();
    public static void EmitXAppear() => XAppear?.Invoke();
    public static void EmitFadeOut() => FadeOut?.Invoke();
    public static void EmitFinalFadeOut() => FinalFadeOut?.Invoke();
    public static void EmitPause() => Pause?.Invoke();
    public static void EmitUnpause() => Unpause?.Invoke();
    public static void EmitPauseMenuOpened() => PauseMenuOpened?.Invoke();
    public static void EmitPauseMenuClosed() => PauseMenuClosed?.Invoke();
    public static void EmitUpdateOptions() => UpdateOptions?.Invoke();
    public static void EmitCutsceneStart() => CutsceneStart?.Invoke();
    public static void EmitEndCutsceneStart() => EndCutsceneStart?.Invoke();
    public static void EmitCutsceneOver() => CutsceneOver?.Invoke();
    public static void EmitNoahsParkCutsceneStart() => NoahsParkCutsceneStart?.Invoke();
    public static void EmitNoahsParkCutsceneEnd() => NoahsParkCutsceneEnd?.Invoke();
    public static void EmitReachedCheckpoint(X8Checkpoint c) => ReachedCheckpoint?.Invoke(c);
    public static void EmitMovedPlayerToCheckpoint(X8Checkpoint c) => MovedPlayerToCheckpoint?.Invoke(c);
    public static void EmitWeaponGet(string weapon, string[] armor) => WeaponGet?.Invoke(weapon, armor);

    public static void EmitPlayStageSong() => PlayStageSong?.Invoke();
    public static void EmitPlayBossMusic() => PlayBossMusic?.Invoke();
    public static void EmitPlayAngryBossMusic() => PlayAngryBossMusic?.Invoke();
    public static void EmitPlayStageClearMusic() => PlayStageClearMusic?.Invoke();
    public static void EmitPlayMinibossMusic() => PlayMinibossMusic?.Invoke();
    public static void EmitNormalMusicVolume() => NormalMusicVolume?.Invoke();
    public static void EmitHalfMusicVolume() => HalfMusicVolume?.Invoke();

    public static void EmitBossDoor(bool open) { if (open) BossDoorOpen?.Invoke(); else BossDoorClosed?.Invoke(); }
    public static void EmitBossDoorExploded() => BossDoorExploded?.Invoke();
    public static void EmitBossCutsceneStart() => BossCutsceneStart?.Invoke();
    public static void EmitVileDoor(bool open) { if (open) VileDoorOpen?.Invoke(); else VileDoorClosed?.Invoke(); }
    public static void EmitVileDoorExploded() => VileDoorExploded?.Invoke();
    public static void EmitVileCutsceneStart() => VileCutsceneStart?.Invoke();
    public static void EmitVileDefeated() => VileDefeated?.Invoke();
    public static void EmitBossStart(GameObject boss) => BossStart?.Invoke(boss);
    public static void EmitBossHealthAppear(GameObject boss) => BossHealthAppear?.Invoke(boss);
    public static void EmitBossHealthHide() => BossHealthHide?.Invoke();
    public static void EmitBossDeathScreenFlash() => BossDeathScreenFlash?.Invoke();
    public static void EmitGatewayCrystalGet(string n) => GatewayCrystalGet?.Invoke(n);
    public static void EmitGatewayBossSpawned(string n) => GatewayBossSpawned?.Invoke(n);
    public static void EmitGatewayBossDefeated(string n) => GatewayBossDefeated?.Invoke(n);
    public static void EmitGatewayLockCapsules() => GatewayLockCapsules?.Invoke();
    public static void EmitGatewayUnlockCapsules() => GatewayUnlockCapsules?.Invoke();
    public static void EmitGatewayFinalSection() => GatewayFinalSection?.Invoke();
    public static void EmitLumineDeath() => LumineDeath?.Invoke();
    public static void EmitLumineWentSeraph() => LumineWentSeraph?.Invoke();
    public static void EmitLumineDesperation() => LumineDesperation?.Invoke();
    public static void EmitBeatSeraphLumine() => BeatSeraphLumine?.Invoke();

    public static void EmitScreenshake(float amount) => Screenshake?.Invoke(amount);
    public static void EmitNewCameraFocus(GameObject f) => NewCameraFocus?.Invoke(f);
    public static void EmitCameraOffset(Vector2 offset, float duration) => CameraOffset?.Invoke(offset, duration);
    public static void EmitCameraFollowTarget() => CameraFollowTarget?.Invoke();
    public static void EmitCameraMovementConcluded() => CameraMovementConcluded?.Invoke();
    public static void EmitNewCameraLimits() => NewCameraLimits?.Invoke();

    public static void EmitGigacrash() => Gigacrash?.Invoke();
    public static void EmitXDrive() => XDrive?.Invoke();
    public static void EmitCapsuleOpen() => CapsuleOpen?.Invoke();
    public static void EmitCapsuleDialogueEnd() => CapsuleDialogueEnd?.Invoke();
    public static void EmitStageTeleport(bool start) { if (start) StageTeleport?.Invoke(); else StageTeleportEnd?.Invoke(); }
    public static void EmitStageRotate(bool start) { if (start) StageRotate?.Invoke(); else StageRotateEnd?.Invoke(); }
    public static void EmitDisableUnneededObjects() => DisableUnneededObjects?.Invoke();
    public static void EmitDoorTransition(bool start) { if (start) DoorTransitionStart?.Invoke(); else DoorTransitionEnd?.Invoke(); }
    public static void EmitCollected(string c) => Collected?.Invoke(c);
    public static void EmitCharacterTalking(string n) => CharacterTalking?.Invoke(n);
    public static void EmitStoppedTalking(string n) => StoppedTalking?.Invoke(n);
    public static void EmitGotRankS(string s) => GotRankS?.Invoke(s);
    public static void EmitDialogStarted() => DialogStarted?.Invoke();
    public static void EmitDialogConcluded() => DialogConcluded?.Invoke();
    public static void EmitAlarm() => Alarm?.Invoke();
    public static void EmitDarkness() => Darkness?.Invoke();
    public static void EmitTurnOffAlarm() => TurnOffAlarm?.Invoke();
    public static void EmitTurnOffDarkness() => TurnOffDarkness?.Invoke();
    public static void EmitRespawned(GameObject e) => Respawned?.Invoke(e);
    public static void EmitShowWarning() => ShowWarning?.Invoke();
    public static void EmitWarningDone() => WarningDone?.Invoke();
    public static void EmitShowReady() => ShowReady?.Invoke();
    public static void EmitReadyDone() => ReadyDone?.Invoke();
}
