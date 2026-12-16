using UnityEngine;

/// <summary>
/// Sons do X (portados de Player.tscn): cada ação tem seu próprio AudioSource, como os
/// AudioStreamPlayer de cada habilidade no Godot (tocar de novo reinicia aquele som).
///
///  Jump / DashJump / WallJump / DashWallJump / AirJump -> JUMP.wav
///  Dash e AirDash                                       -> DASH.wav   (-0,68 dB)
///  Wall slide (ao começar)                              -> SLIDE.wav
///  Dano                                                 -> DAMAGE.wav
///  Morte                                                -> X Die.wav  (-10 dB)
///  Tiro nível 0 / 1 / 2+                                -> Regular Shot (-12,7 dB) / MEDIUM_SHOT (-13,8 dB) / CHARGED_SHOT (-10,2 dB)
///  Carga: loop "MMX - Charge" (-13,5 dB) enquanto carrega e CHARGE_MAX (-14 dB) no nível máximo
///
/// Os sons de habilidade variam o pitch entre 1,0 e 1,1 (play_sound do original).
/// O som de pouso existe (LAND.wav) mas no jogo original está desligado por um bug; aqui é opcional.
///
/// Coloque no mesmo objeto do PlayerController2D e arraste os clips (pacote Audio).
/// </summary>
public class PlayerAudio : MonoBehaviour
{
    public PlayerController2D player;

    [Header("Clips")]
    public AudioClip jump;
    public AudioClip dash;
    public AudioClip wallSlide;
    public AudioClip damage;
    public AudioClip death;
    public AudioClip land;
    public AudioClip shotLemon;
    public AudioClip shotMedium;
    public AudioClip shotCharged;
    public AudioClip chargeLoop;
    public AudioClip chargeMax;

    [Header("Volumes (dB, como no Godot)")]
    public float jumpDb = 0f;
    public float dashDb = -0.676f;
    public float slideDb = 0f;
    public float damageDb = 0f;
    public float deathDb = -10f;
    public float landDb = 0f;
    public float shotLemonDb = -12.671f;
    public float shotMediumDb = -13.761f;
    public float shotChargedDb = -10.22f;
    public float chargeLoopDb = -13.5f;
    public float chargeMaxDb = -14f;

    [Header("Opções")]
    public bool playLandSound = false;                     // desligado no original
    public bool randomizePitch = true;                     // 1.0 a 1.1
    [Range(0f, 1f)] public float masterVolume = 1f;

    AudioSource srcJump, srcDash, srcSlide, srcDamage, srcDeath, srcLand, srcShot, srcChargeLoop, srcChargeMax;
    bool playedMax;
    int lastChargeLevel;

    void Awake()
    {
        if (player == null) player = GetComponent<PlayerController2D>();
        srcJump = MakeSource("SFX_Jump");
        srcDash = MakeSource("SFX_Dash");
        srcSlide = MakeSource("SFX_Slide");
        srcDamage = MakeSource("SFX_Damage");
        srcDeath = MakeSource("SFX_Death");
        srcLand = MakeSource("SFX_Land");
        srcShot = MakeSource("SFX_Shot");
        srcChargeLoop = MakeSource("SFX_ChargeLoop");
        srcChargeLoop.loop = true;
        srcChargeMax = MakeSource("SFX_ChargeMax");
    }

    AudioSource MakeSource(string n)
    {
        var go = new GameObject(n);
        go.transform.SetParent(transform, false);
        var s = go.AddComponent<AudioSource>();
        s.playOnAwake = false;
        s.spatialBlend = 0f;                               // 2D
        return s;
    }

    void OnEnable()
    {
        if (!player) return;
        player.Jumped += OnJumped;
        player.StateChanged += OnStateChanged;
        player.Landed += OnLanded;
        player.Damaged += OnDamaged;
        player.Died += OnDied;
        player.ShotFired += OnShotFired;
    }

    void OnDisable()
    {
        if (!player) return;
        player.Jumped -= OnJumped;
        player.StateChanged -= OnStateChanged;
        player.Landed -= OnLanded;
        player.Damaged -= OnDamaged;
        player.Died -= OnDied;
        player.ShotFired -= OnShotFired;
    }

    // ---------------------------------------------------------------- eventos
    void OnJumped() => Play(srcJump, jump, jumpDb, true);

    void OnStateChanged(PlayerController2D.State from, PlayerController2D.State to)
    {
        if (to == PlayerController2D.State.Dash || to == PlayerController2D.State.AirDash)
            Play(srcDash, dash, dashDb, true);
        else if (to == PlayerController2D.State.WallSlide)
            Play(srcSlide, wallSlide, slideDb, true);
    }

    void OnLanded()
    {
        if (playLandSound) Play(srcLand, land, landDb, false);
    }

    void OnDamaged(float amount)
    {
        if (player.CurrentHealth > 0f) Play(srcDamage, damage, damageDb, true);
    }

    void OnDied()
    {
        StopCharge();
        Play(srcDeath, death, deathDb, false);
    }

    void OnShotFired(Projectile p, int level)
    {
        if (level <= 0) Play(srcShot, shotLemon, shotLemonDb, true);
        else if (level == 1) Play(srcShot, shotMedium, shotMediumDb, true);
        else Play(srcShot, shotCharged, shotChargedDb, true);
    }

    // ---------------------------------------------------------------- carga (loop)
    void Update()
    {
        if (player == null) return;
        int level = player.ChargeLevel;                    // 0 = sem carga

        if (level > 0 && lastChargeLevel == 0 && chargeLoop)
        {
            srcChargeLoop.clip = chargeLoop;
            srcChargeLoop.volume = DbToLinear(chargeLoopDb) * masterVolume;
            srcChargeLoop.pitch = 1f;
            srcChargeLoop.Play();
        }
        else if (level == 0 && lastChargeLevel > 0) StopCharge();

        if (level >= 3 && !playedMax && chargeMax)
        {
            playedMax = true;
            srcChargeMax.clip = chargeMax;
            srcChargeMax.volume = DbToLinear(chargeMaxDb) * masterVolume;
            srcChargeMax.Play();
        }
        lastChargeLevel = level;
    }

    void StopCharge()
    {
        srcChargeLoop.Stop();
        srcChargeMax.Stop();
        playedMax = false;
    }

    // ---------------------------------------------------------------- util
    void Play(AudioSource src, AudioClip clip, float db, bool pitch)
    {
        if (clip == null || src == null) return;
        src.Stop();
        src.clip = clip;
        src.volume = DbToLinear(db) * masterVolume;
        src.pitch = (pitch && randomizePitch) ? Random.Range(1f, 1.1f) : 1f;
        src.Play();
    }

    static float DbToLinear(float db) => Mathf.Clamp01(Mathf.Pow(10f, db / 20f));
}
