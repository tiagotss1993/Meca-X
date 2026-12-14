using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// Entrada do X na fase: o "beam" (Actors/Modules/Intro.gd).
///  1. O sprite aparece 160 px acima, em 'beam' (1 quadro), e desce a 420 px/s.
///  2. Ao chegar a 8 px do corpo, o corpo desce junto a 420 px/s até o chão (raycast para baixo).
///  3. 'beam_in' (X se materializa, 0.26 s) -> 'beam_armor' (2.16 s; no Godot chama-se beam_equip).
///  4. Em 0.55 s de beam_armor: som MM Equip + evento XAppear (pisca as cores da armadura).
///  5. Devolve o controle e dispara GameplayStart.
/// Inicia sozinho quando o texto READY termina (X8IntroText.IntroFinished), ou chame Begin().
///
/// O sprite (SpriteRenderer + Animator) precisa estar num objeto FILHO do corpo físico, senão mover o sprite mexe no corpo.
/// </summary>
public class PlayerIntro : MonoBehaviour
{
    public PlayerController2D player;
    public PlayerAnimationBridge bridge;
    public Transform sprite;                          // filho com o SpriteRenderer (padrão: bridge.transform)
    public X8Hud hud;                                 // opcional: usa hud.Intro.IntroFinished como gatilho
    public LayerMask groundMask;
    public float pixelsPerUnit = 16f;

    [Header("Beam")]
    public float beamSpeed = 420f;                    // px/s
    public float startHeight = 160f;                  // px acima do corpo
    public bool skipIntro = false;                    // debug: pula direto para o jogo
    public bool hideUntilIntro = true;

    [Header("Gatilho")]
    public bool waitForReady = true;                  // true: espera o READY (X8Hud). false: não depende do HUD
    public bool beginOnStart = false;                 // true: faz o beam assim que a cena começa (sem READY)

    [Header("Animações (tags)")]
    public string beam = "beam";
    public string beamIn = "beam_in";
    public string beamEquip = "beam_armor";           // no .res do Godot chamava-se beam_equip
    public float beamInFallback = 0.26f;
    public float beamEquipFallback = 2.159f;

    [Header("Áudio")]
    public AudioClip fadeInClip;                      // 17 - MMX - X Fade In  (-14 dB)
    public AudioClip equipClip;                       // MM - Equip            (-9 dB, pitch 1.19)
    [Range(0f, 1f)] public float fadeInVolume = 0.2f;
    [Range(0f, 1f)] public float equipVolume = 0.355f;

    public event Action Finished;
    public bool IsRunning { get; private set; }

    AudioSource audioSrc;
    SpriteRenderer sr;
    float U(float px) => px / pixelsPerUnit;

    void Awake()
    {
        if (player == null) player = GetComponentInParent<PlayerController2D>();
        if (bridge == null) bridge = GetComponentInChildren<PlayerAnimationBridge>();
        if (sprite == null && bridge != null) sprite = bridge.transform;
        sr = sprite ? sprite.GetComponentInChildren<SpriteRenderer>() : null;
        audioSrc = gameObject.AddComponent<AudioSource>();
        audioSrc.playOnAwake = false;
    }

    void Start()
    {
        if (skipIntro)
        {
            if (player) player.StartListeningToInputs();
            PlayerEvents.RaiseXAppear();
            PlayerEvents.RaiseGameplayStart();
            return;
        }
        if (hideUntilIntro && sr) sr.enabled = false;
        player.CutsceneDeactivate();
        player.ForceMovement();
        bridge.SetOverride(true);                      // segura as animações até o READY terminar
        if (beginOnStart) { Begin(); return; }            // sem READY
        if (!waitForReady) return;                        // espera você chamar Begin()
        if (hud == null) hud = FindObjectOfType<X8Hud>();
        if (hud != null && hud.Intro != null) hud.Intro.IntroFinished += Begin;
    }

    void OnDestroy()
    {
        if (hud != null && hud.Intro != null) hud.Intro.IntroFinished -= Begin;
    }

    public void Begin()
    {
        if (IsRunning) return;
        StartCoroutine(Run());
    }

    IEnumerator Run()
    {
        IsRunning = true;
        Vector3 originalLocal = sprite.localPosition;

        player.CutsceneDeactivate();
        player.ForceMovement();
        bridge.SetOverride(true);
        bridge.PlayOverride(beam);
        if (sr) sr.enabled = true;
        Play(fadeInClip, fadeInVolume, 1f);

        // 1) o sprite cai do alto até 8 px do corpo
        sprite.localPosition = new Vector3(originalLocal.x, originalLocal.y + U(startHeight), originalLocal.z);
        while (sprite.localPosition.y - originalLocal.y > U(8f))
        {
            var p = sprite.localPosition;
            p.y -= U(beamSpeed) * Time.deltaTime;
            sprite.localPosition = p;
            yield return null;
        }
        sprite.localPosition = new Vector3(originalLocal.x, originalLocal.y + U(4f), originalLocal.z);

        // 2) o corpo desce até o chão
        var col = player.GetComponent<Collider2D>();
        var wait = new WaitForFixedUpdate();
        for (int guard = 0; guard < 2000; guard++)
        {
            RaycastHit2D hit = Physics2D.Raycast(col.bounds.center, Vector2.down, 1000f / pixelsPerUnit, groundMask);
            if (hit.collider == null) { player.MoveY(-beamSpeed * Time.fixedDeltaTime); yield return wait; continue; }
            float gap = col.bounds.min.y - hit.point.y;
            if (gap <= U(1f)) { player.SetY(player.transform.position.y - Mathf.Max(0f, gap)); break; }
            float step = Mathf.Min(U(beamSpeed) * Time.fixedDeltaTime, gap);
            player.SetY(player.transform.position.y - step);
            yield return wait;
        }
        sprite.localPosition = originalLocal;

        // 3) beam_in
        float len = bridge.PlayOverride(beamIn);
        yield return new WaitForSeconds(len > 0f ? len : beamInFallback);

        // 4) beam_armor + trovão aos 0.55 s
        len = bridge.PlayOverride(beamEquip);
        if (len <= 0f) len = beamEquipFallback;
        float t = 0f; bool thunder = false;
        while (t < len)
        {
            t += Time.deltaTime;
            if (!thunder && t > 0.55f)
            {
                thunder = true;
                Play(equipClip, equipVolume, 1.19f);
                PlayerEvents.RaiseXAppear();
            }
            yield return null;
        }

        // 5) fim: devolve o controle
        bridge.SetOverride(false);
        player.StopForcedMovement();
        player.StartListeningToInputs();
        PlayerEvents.RaiseGameplayStart();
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
