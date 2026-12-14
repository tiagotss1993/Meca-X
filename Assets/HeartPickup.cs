using System.Collections;
using UnityEngine;

/// <summary>
/// Coração de vida (Objects/LifeUp.tscn + LifeUp.gd). Um por chefe: life_up_panda, _yeti, _manowar, _rooster,
/// _trilobyte, _mantis, _antonion, _sunflower. Cada um dá +2 de vida máxima (e recupera 2).
///
/// Sequência: o jogador encosta -> o jogo "pausa" (GamePause), o coração some, toca o som Sub Tank-Heart Powerup,
/// o id entra no save; após 1.5 s a barra cresce 1 por vez (0.06 s entre os dois) com o som Life Gain; despausa.
/// Se o id já está no save, o coração nem aparece.
///
/// Montagem: objeto com SpriteRenderer + este script. O BoxCollider2D trigger de 8x8 px é criado sozinho.
/// O Rigidbody2D do jogador faz o trigger funcionar.
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public class HeartPickup : MonoBehaviour
{
    public string collectibleName = "life_up_panda";
    public Texture2D sheet;                           // heart.png (128x128, grade 4x4 de 32 px)
    public AudioClip collectClip;                     // 14 - MMX - X Sub Tank-Heart Powerup
    public AudioClip healClip;                        // 12 - MMX - X Life Gain
    [Range(0f, 1f)] public float volume = 0.59f;      // -4.554 dB
    public float fps = 18f;
    public float pixelsPerUnit = 16f;
    public int amountToIncrease = 2;
    public float startDelay = 1.5f;
    public float tickInterval = 0.06f;

    SpriteRenderer sr;
    AudioSource audioSrc;
    Sprite[] frames;
    bool executing;

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        audioSrc = gameObject.AddComponent<AudioSource>();
        audioSrc.playOnAwake = false;

        var col = GetComponent<Collider2D>();
        if (col == null)
        {
            var box = gameObject.AddComponent<BoxCollider2D>();
            box.size = new Vector2(8f / pixelsPerUnit, 8f / pixelsPerUnit);
            col = box;
        }
        col.isTrigger = true;

        if (sheet != null)
        {
            sheet.filterMode = FilterMode.Point;
            frames = new Sprite[16];
            for (int i = 0; i < 16; i++)
            {
                int c = i % 4, r = i / 4;
                frames[i] = Sprite.Create(sheet, new Rect(c * 32, sheet.height - (r + 1) * 32, 32, 32),
                                          new Vector2(0.5f, 0.5f), pixelsPerUnit);
            }
            sr.sprite = frames[0];
        }
    }

    void Start()
    {
        if (X8Collectibles.Has(collectibleName)) Destroy(gameObject);      // handle_already_got
    }

    void Update()
    {
        if (frames != null && !executing) sr.sprite = frames[(int)(Time.time * fps) % frames.Length];
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (executing) return;
        var player = other.GetComponentInParent<PlayerController2D>();
        if (player == null) return;
        StartCoroutine(Collect(player));
    }

    IEnumerator Collect(PlayerController2D player)
    {
        executing = true;
        string pauseId = "heart_" + collectibleName;
        GamePause.Pause(pauseId);
        sr.enabled = false;
        Play(collectClip);
        X8Collectibles.Add(collectibleName);

        yield return new WaitForSeconds(startDelay);
        for (int i = 0; i < amountToIncrease; i++)
        {
            player.AddMaxHealth(1f);
            player.Heal(1f);
            Play(healClip);
            if (i < amountToIncrease - 1) yield return new WaitForSeconds(tickInterval);
        }

        GamePause.Unpause(pauseId);
        float tail = Mathf.Max(collectClip != null ? collectClip.length : 0f, healClip != null ? healClip.length : 0f);
        Destroy(gameObject, tail);
    }

    void Play(AudioClip c) { if (c != null) audioSrc.PlayOneShot(c, volume); }
}
