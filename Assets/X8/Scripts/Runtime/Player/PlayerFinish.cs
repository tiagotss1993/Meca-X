using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// Saída do X ao fechar a fase (Actors/Modules/Finish.gd):
///  - Tira o controle, toca a música de stage clear (evento PlayStageClearMusic).
///  - Com o X no chão, espera 3.8 s (duração da música) e faz a pose 'victory' (0.88 s) com o som Upgrade Complete.
///    Sem pose (DisableVictoryEnding): espera 1.5 s no chão.
///  - 'beam_in' ao CONTRÁRIO (X se desmaterializa), depois 'beam' e o sprite sobe a 640 px/s (som X Fade Out).
///  - 1 s depois dispara LevelEnded (GameManager.end_level).
/// Também serve de beam out em cutscenes: chame BeamOut(). Dispare com Begin() ou o evento PlayerEvents.StageClear.
/// </summary>
public class PlayerFinish : MonoBehaviour
{
    public PlayerController2D player;
    public PlayerAnimationBridge bridge;
    public Transform sprite;                          // filho com SpriteRenderer/Animator
    public bool listenToStageClear = true;
    public float beamSpeed = 640f;                    // px/s (no Player.tscn o Finish usa 640)
    public float pixelsPerUnit = 16f;
    public float stageClearSongDuration = 3.8f;
    public bool victoryPoseAndMusic = true;

    [Header("Animações (tags)")]
    public string idle = "idle", victory = "victory", beamIn = "beam_in", beam = "beam";
    public float victoryFallback = 0.876f, beamInFallback = 0.26f;

    [Header("Áudio")]
    public AudioClip victoryClip;                     // 16 - MMX - X Upgrade Complete (-8 dB)
    public AudioClip beamOutClip;                     // 18 - MMX - X Fade Out (-6.555 dB, pitch 1.19)
    [Range(0f, 1f)] public float victoryVolume = 0.4f;
    [Range(0f, 1f)] public float beamOutVolume = 0.47f;

    public event Action Finished;
    public bool IsRunning { get; private set; }

    AudioSource audioSrc;
    float U(float px) => px / pixelsPerUnit;

    void Awake()
    {
        if (player == null) player = GetComponentInParent<PlayerController2D>();
        if (bridge == null) bridge = GetComponentInChildren<PlayerAnimationBridge>();
        if (sprite == null && bridge != null) sprite = bridge.transform;
        audioSrc = gameObject.AddComponent<AudioSource>();
        audioSrc.playOnAwake = false;
    }

    void OnEnable()
    {
        PlayerEvents.StageClear += OnStageClear;
        PlayerEvents.DisableVictoryEnding += OnDisableVictory;
    }

    void OnDisable()
    {
        PlayerEvents.StageClear -= OnStageClear;
        PlayerEvents.DisableVictoryEnding -= OnDisableVictory;
    }

    void OnStageClear() { if (listenToStageClear) Begin(); }
    void OnDisableVictory() { victoryPoseAndMusic = false; }

    public void Begin()
    {
        if (IsRunning) return;
        StartCoroutine(RunFinish());
    }

    /// <summary>Só o beam out (FinalCutscene.beam_out): beam_in ao contrário, depois o X sobe. Sem LevelEnded.</summary>
    public void BeamOut(float travelPixels = 600f, float duration = 1f)
    {
        if (IsRunning) return;
        StartCoroutine(RunBeamOut(travelPixels, duration, false));
    }

    IEnumerator RunFinish()
    {
        IsRunning = true;
        player.CutsceneDeactivate();                  // a física continua (gravidade): ele cai e fica parado
        if (victoryPoseAndMusic) PlayerEvents.RaisePlayStageClearMusic();

        float timer = 0f;
        bool victoryDone = false;
        while (!victoryDone)
        {
            timer += Time.deltaTime;
            if (player.IsGrounded)
            {
                if (victoryPoseAndMusic)
                {
                    if (timer > stageClearSongDuration)
                    {
                        float len = bridge.PlayOverride(victory);
                        Play(victoryClip, victoryVolume, 1f);
                        yield return new WaitForSeconds(len > 0f ? len : victoryFallback);
                        victoryDone = true;
                    }
                }
                else if (timer > 1.5f) victoryDone = true;
            }
            yield return null;
        }

        yield return RunBeamOut(1000f, 1f, true);
    }

    IEnumerator RunBeamOut(float travelPixels, float duration, bool endLevel)
    {
        IsRunning = true;
        player.CutsceneDeactivate();
        player.ForceMovement();
        bridge.SetOverride(true);

        float len = bridge.PlayOverride(beamIn, true);                 // desmaterializa
        yield return new WaitForSeconds(len > 0f ? len : beamInFallback);

        bridge.PlayOverride(beam);
        Play(beamOutClip, beamOutVolume, 1.19f);

        float t = 0f;
        float speed = endLevel ? U(beamSpeed) : U(travelPixels) / Mathf.Max(0.01f, duration);
        while (t < duration)
        {
            t += Time.deltaTime;
            var p = sprite.localPosition;
            p.y += speed * Time.deltaTime;
            sprite.localPosition = p;
            yield return null;
        }

        if (endLevel) PlayerEvents.RaiseLevelEnded();
        IsRunning = false;
        Finished?.Invoke();
    }

    void Play(AudioClip c, float vol, float pitch)
    {
        if (c == null) return;
        audioSrc.pitch = pitch;
        audioSrc.PlayOneShot(c, vol);
    }
}
