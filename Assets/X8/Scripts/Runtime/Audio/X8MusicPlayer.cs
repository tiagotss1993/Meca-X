using UnityEngine;

/// <summary>
/// Porte de music_player.gd (+ SongWithIntro): toca intro → loop, fades e trilhas de chefe/stage clear/cápsula.
/// Um por fase (AudioSource no mesmo objeto). Escuta X8GameEvents / PlayerEvents como o original.
/// Volume em dB como no Godot (-6 padrão); o AudioSource recebe o valor linear.
/// </summary>
[RequireComponent(typeof(AudioSource))]
public class X8MusicPlayer : MonoBehaviour
{
    public static X8MusicPlayer Instance { get; private set; }

    public bool debugLogs;
    public bool stopSongOnDialogue = true;
    public AudioClip bossIntro, bossSong, angryBossIntro, angryBossSong, stageClearSong, capsuleSong,
                     stageIntro, stageSong, minibossIntro, minibossSong;
    public bool playAngryBossTheme = true;
    public float volumeDb = -6f;                    // 'volume' (alvo)

    AudioSource src;
    float currentDb;
    bool fadeIn, fadeOut, slowFadeOut, capsule;
    AudioClip queuedSong; float nextSongIn;
    float savedVolume;

    void Awake()
    {
        src = GetComponent<AudioSource>();
        Instance = this;
        if (!stageSong && src.clip) stageSong = src.clip;
        currentDb = volumeDb;
    }

    void OnEnable()
    {
        X8GameEvents.CutsceneStart += StartFadeOut; X8GameEvents.EndCutsceneStart += StartFadeOut;
        X8GameEvents.BossDoorOpen += StartFadeOut; X8GameEvents.CapsuleOpen += CapsuleFadeOutAndSong;
        X8GameEvents.CapsuleDialogueEnd += StartFadeIn;
        PlayerEvents.PlayerDeath += StartSlowFadeOut;
        X8GameEvents.PlayMinibossMusic += PlayMinibossSong; X8GameEvents.PlayBossMusic += PlayBossSong;
        X8GameEvents.PlayAngryBossMusic += PlayAngryBossSong; X8GameEvents.StageClear += PlayStageClearSong;
        X8GameEvents.PlayStageSong += PlayStageSong;
        X8GameEvents.HalfMusicVolume += OnHalf; X8GameEvents.NormalMusicVolume += OnNormal;
    }
    void OnDisable()
    {
        X8GameEvents.CutsceneStart -= StartFadeOut; X8GameEvents.EndCutsceneStart -= StartFadeOut;
        X8GameEvents.BossDoorOpen -= StartFadeOut; X8GameEvents.CapsuleOpen -= CapsuleFadeOutAndSong;
        X8GameEvents.CapsuleDialogueEnd -= StartFadeIn;
        PlayerEvents.PlayerDeath -= StartSlowFadeOut;
        X8GameEvents.PlayMinibossMusic -= PlayMinibossSong; X8GameEvents.PlayBossMusic -= PlayBossSong;
        X8GameEvents.PlayAngryBossMusic -= PlayAngryBossSong; X8GameEvents.StageClear -= PlayStageClearSong;
        X8GameEvents.PlayStageSong -= PlayStageSong;
        X8GameEvents.HalfMusicVolume -= OnHalf; X8GameEvents.NormalMusicVolume -= OnNormal;
        if (Instance == this) Instance = null;
    }

    void Log(string m) { if (debugLogs) Debug.Log("Music: " + m, this); }
    void SetDb(float db) { currentDb = db; src.volume = Mathf.Pow(10f, db / 20f) * X8Configurations.GetVolume("Music"); }

    // ---- volume (GameManager.half_music_volume) ----
    void OnHalf() { savedVolume = currentDb; SetDb(currentDb - 10f); }
    void OnNormal() { SetDb(savedVolume != 0f ? savedVolume : volumeDb); }

    // ---- fades ----
    void CapsuleFadeOutAndSong() { StartFadeOut(); capsule = true; }
    void StartFadeOut() { Log("Fade Out"); fadeOut = true; fadeIn = false; capsule = false; }
    public void StartFadeIn() { Log("Fade In"); fadeOut = false; slowFadeOut = false; fadeIn = true; capsule = false; }
    void StartSlowFadeOut() { Log("Slow Fade Out"); slowFadeOut = true; fadeIn = false; capsule = false; }
    public void ResetFadeOut() { fadeOut = false; slowFadeOut = false; SetDb(volumeDb); }

    // ---- músicas ----
    public void PlayStageSong() { SetDb(volumeDb); QueueLoopIfNeeded(stageIntro, stageSong); fadeOut = false; slowFadeOut = false; src.Play(); }
    public void PlayStageSongRegardlessOfVolume() { QueueLoopIfNeeded(stageIntro, stageSong); fadeOut = false; slowFadeOut = false; src.Play(); }

    public void PlayAngryBossSong()
    {
        if (!playAngryBossTheme || src.clip == angryBossIntro || src.clip == angryBossSong) return;
        QueueLoopIfNeeded(angryBossIntro, angryBossSong); fadeOut = false; SetDb(volumeDb); src.Play();
    }
    public void PlayStageClearSong() { src.clip = stageClearSong; src.loop = false; fadeOut = false; slowFadeOut = false; SetDb(volumeDb); src.Play(); }
    public void PlayBossSong() { QueueLoopIfNeeded(bossIntro, bossSong); fadeOut = false; slowFadeOut = false; SetDb(volumeDb); src.Play(); }
    public void PlayMinibossSong() { SetDb(volumeDb); QueueLoopIfNeeded(minibossIntro, minibossSong); fadeOut = false; slowFadeOut = false; src.Play(); }

    void QueueLoopIfNeeded(AudioClip intro, AudioClip loop)
    {
        queuedSong = null;
        if (intro) { src.clip = intro; src.loop = false; nextSongIn = intro.length; queuedSong = loop; }
        else { src.clip = loop; src.loop = true; }
    }

    public void PlaySong(AudioClip song, AudioClip intro = null)
    {
        StartFadeIn();
        if ((intro && src.clip == intro) || src.clip == song) return;
        QueueLoopIfNeeded(intro, song); src.Play();
    }
    public void PlaySong(X8Song song) => PlaySong(song.loop, song.intro);

    public void PlaySongWithoutFadeIn(AudioClip song, AudioClip intro = null)
    {
        ResetFadeOut();
        if ((intro && src.clip == intro) || src.clip == song) return;
        QueueLoopIfNeeded(intro, song); src.Play();
    }

    public bool IsStream(AudioClip song, AudioClip intro = null) => src.clip == song || src.clip == intro;
    public bool IsPlayingBossSong() => src.clip == bossIntro || src.clip == bossSong;
    public bool IsPlayingMinibossSong() => src.clip == minibossIntro || src.clip == minibossSong;

    void FixedUpdate()
    {
        if (queuedSong && src.isPlaying && src.time >= nextSongIn - 0.02f)   // troca perto do fim da intro
        {
            src.clip = queuedSong; src.loop = true; src.Play(); queuedSong = null;
        }
    }

    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        if (fadeOut)
        {
            SetDb(Mathf.Lerp(currentDb, -80f, dt / 4f));
            if (capsule && currentDb <= -25f) { PlaySong(capsuleSong); capsule = false; Log("Playing Capsule Song"); }
        }
        else if (slowFadeOut) SetDb(Mathf.Lerp(currentDb, -80f, dt / 8f));
        else if (fadeIn) SetDb(Mathf.Lerp(currentDb, volumeDb, dt * 4f));
    }
}
