using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Texto "READY" e "WARNING" (HUD/intro_text.gd + intro.png).
/// intro.png = grade 6x5 de quadros 64x16: ready 0-12 (15 fps, sem loop), ready_blink 13-14 (10 fps, loop),
/// warning 15-27 (15 fps, sem loop), warning_blink 28-29 (10 fps, loop).
/// READY some após 'duration' (1.2 s) e emite IntroFinished; WARNING some após 1.75 s e emite WarningDone.
/// Tempo conta a partir do fim da animação inicial (como no original).
/// </summary>
[RequireComponent(typeof(Image))]
public class X8IntroText : MonoBehaviour
{
    public Texture2D sheet;                    // intro.png
    public float duration = 1.2f;
    public float warningDuration = 1.75f;
    public bool debugMode = false;             // pula o WARNING (inicia o boss direto)
    public AudioClip alertClip;                // 38 - MMX - Alert 2
    [Range(0f, 1f)] public float alertVolume = 0.316f;   // -10 dB

    public event Action IntroFinished;         // GameManager.emit_intro_signal()
    public event Action WarningDone;           // warning_done -> start_boss

    Image image;
    AudioSource audioSrc;
    Sprite[] frames;
    string anim = "";
    float animTime;
    bool animFinished;
    float timer;

    struct Clip { public int from, to; public float fps; public bool loop; }
    static readonly System.Collections.Generic.Dictionary<string, Clip> Clips = new System.Collections.Generic.Dictionary<string, Clip>
    {
        { "ready",         new Clip { from = 0,  to = 12, fps = 15f, loop = false } },
        { "ready_blink",   new Clip { from = 13, to = 14, fps = 10f, loop = true  } },
        { "warning",       new Clip { from = 15, to = 27, fps = 15f, loop = false } },
        { "warning_blink", new Clip { from = 28, to = 29, fps = 10f, loop = true  } },
    };

    void Awake()
    {
        image = GetComponent<Image>();
        image.raycastTarget = false;
        image.preserveAspect = false;
        audioSrc = gameObject.AddComponent<AudioSource>();
        audioSrc.playOnAwake = false;
        audioSrc.volume = alertVolume;
        image.enabled = false;
    }

    void OnEnable()
    {
        X8HudEvents.StageStart += DisplayReady;
        X8HudEvents.ShowWarning += DisplayWarning;
    }

    void OnDisable()
    {
        X8HudEvents.StageStart -= DisplayReady;
        X8HudEvents.ShowWarning -= DisplayWarning;
    }

    public void Setup(Texture2D introSheet, AudioClip alert)
    {
        sheet = introSheet; alertClip = alert; frames = null;
    }

    void BuildFrames()
    {
        if (sheet == null) return;
        sheet.filterMode = FilterMode.Point;
        frames = new Sprite[30];
        for (int i = 0; i < 30; i++)
        {
            int col = i % 6, row = i / 6;
            var r = new Rect(col * 64, sheet.height - (row + 1) * 16, 64, 16);   // y do Aseprite é de cima
            frames[i] = Sprite.Create(sheet, r, new Vector2(0.5f, 0.5f), 1f);
        }
    }

    // O objeto fica sempre ativo (para continuar ouvindo os eventos); só a Image é escondida.
    public void DisplayReady() { Show("ready"); }

    public void DisplayWarning()
    {
        if (debugMode) { WarningDone?.Invoke(); return; }
        Show("warning");
        if (alertClip != null) audioSrc.PlayOneShot(alertClip, alertVolume);
    }

    void Show(string name)
    {
        if (frames == null) BuildFrames();
        image.enabled = true;
        Play(name);
        timer = 0f;
    }

    void Play(string name)
    {
        anim = name; animTime = 0f; animFinished = false;
        SetFrame(Clips[name].from);
    }

    void SetFrame(int i) { if (frames != null) image.sprite = frames[i]; }

    void Update()
    {
        if (string.IsNullOrEmpty(anim)) return;
        var c = Clips[anim];
        int count = c.to - c.from + 1;
        animTime += Time.unscaledDeltaTime;
        int idx = Mathf.FloorToInt(animTime * c.fps);
        if (c.loop) idx %= count;
        else if (idx >= count)
        {
            idx = count - 1;
            if (!animFinished)
            {
                animFinished = true;
                OnAnimationFinished();
            }
        }
        SetFrame(c.from + idx);

        if (timer > 0f)
        {
            timer += Time.unscaledDeltaTime;
            if (anim.StartsWith("ready") && timer > duration) { IntroFinished?.Invoke(); Deactivate(); }
            else if (anim.StartsWith("warning") && timer > warningDuration) { WarningDone?.Invoke(); Deactivate(); }
        }
    }

    void OnAnimationFinished()                        // _on_animatedSprite_animation_finished
    {
        if (!anim.Contains("blink")) { Play(anim + "_blink"); timer = 0.01f; }
    }

    void Deactivate() { timer = 0f; anim = ""; image.enabled = false; }
}
