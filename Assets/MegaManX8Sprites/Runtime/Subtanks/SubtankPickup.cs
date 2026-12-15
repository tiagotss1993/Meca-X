using System.Collections;
using UnityEngine;

/// <summary>
/// Objects/Pickups/SubTank.tscn + SubTank.gd. Fases: Inferno subtank_rooster (6208,4116), MetalValley subtank_trilobyte (853,877),
/// CentralWhite subtank_yeti (934,-921), TroiaBase subtank_sunflower (7712,-887) (posições Godot em px, y para baixo).
/// Ao encostar: pausa o jogo, some, toca "Sub Tank-Heart Powerup", entra no save; 1.5 s depois equipa o tanque (vida 0) e despausa.
/// Montagem: objeto com SpriteRenderer + este script. O trigger de 8x8 px é criado sozinho.
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public class SubtankPickup : MonoBehaviour
{
    public string collectibleName = "subtank_rooster";   // padrão do Godot; mude por fase
    public Texture2D sheet;                              // subtank.png (40x20: 2 quadros de 20x20, 24 fps)
    public AudioClip collectClip;                        // 14 - MMX - X Sub Tank-Heart Powerup
    [Range(0f, 1f)] public float volume = 0.59f;         // -4.554 dB
    public float fps = 24f;
    public float pixelsPerUnit = 16f;
    public float equipDelay = 1.5f;
    public int sortingOrder = 10;                        // z_index = 10

    SpriteRenderer sr;
    AudioSource audioSrc;
    Sprite[] frames;
    bool executing;

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        sr.sortingOrder = sortingOrder;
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
            frames = new Sprite[2];
            for (int i = 0; i < 2; i++)
                frames[i] = Sprite.Create(sheet, new Rect(i * 20, 0, 20, 20), new Vector2(0.5f, 0.5f), pixelsPerUnit);
            sr.sprite = frames[0];
        }
    }

    void Start() { if (X8Collectibles.Has(collectibleName)) Destroy(gameObject); }   // handle_already_got

    void Update()
    {
        if (frames != null && !executing) sr.sprite = frames[(int)(Time.unscaledTime * fps) % frames.Length];   // roda mesmo pausado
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
        string pauseId = "subtank_" + collectibleName;
        GamePause.Pause(pauseId);
        sr.enabled = false;
        if (collectClip) audioSrc.PlayOneShot(collectClip, volume);
        X8Collectibles.Add(collectibleName);

        yield return new WaitForSecondsRealtime(equipDelay);

        GamePause.Unpause(pauseId);
        var mgr = player.GetComponent<X8SubtankManager>();
        X8Subtanks.SetSavedHealth(collectibleName, 0);                  // GlobalVariables.set(name, 0)
        if (mgr) mgr.Equip(collectibleName);
        X8Subtanks.CheckAchievement();
        Destroy(gameObject, collectClip ? Mathf.Max(0f, collectClip.length - equipDelay) : 0f);
    }
}
