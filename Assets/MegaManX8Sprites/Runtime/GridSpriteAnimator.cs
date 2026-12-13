using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Animação de sprite sheet em grade (hframes x vframes), igual ao SpriteEffect.gd do Godot:
/// os frames avançam a "fps" quadros por segundo, da esquerda para a direita, de cima para baixo.
/// Usado para poeira do dash, impacto do tiro etc. Pode ser criado por código (Create) ou no Inspector.
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public class GridSpriteAnimator : MonoBehaviour
{
    public Texture2D texture;
    public int hframes = 1;
    public int vframes = 1;
    public float fps = 24f;
    public bool loop;
    public bool destroyOnEnd = true;
    public float pixelsPerUnit = 16f;
    [Range(0f, 1f)] public float flipXChance;
    [Range(0f, 1f)] public float flipYChance;

    SpriteRenderer sr;
    Sprite[] frames;
    float time;

    // ---------------------------------------------------------------- cache de fatiamento
    static readonly Dictionary<string, Sprite[]> cache = new Dictionary<string, Sprite[]>();

    /// <summary>Fatia a textura em grade (ordem do Godot: esquerda->direita, cima->baixo). Pivot no centro.</summary>
    public static Sprite[] Slice(Texture2D tex, int h, int v, float ppu)
    {
        string key = $"{tex.GetEntityId()}_{h}_{v}_{ppu}";
        if (cache.TryGetValue(key, out var cached) && cached != null && cached.Length > 0 && cached[0] != null) return cached;

        tex.filterMode = FilterMode.Point;
        float cw = tex.width / (float)h, ch = tex.height / (float)v;
        var list = new Sprite[h * v];
        for (int r = 0; r < v; r++)
            for (int c = 0; c < h; c++)
                list[r * h + c] = Sprite.Create(tex, new Rect(c * cw, (v - 1 - r) * ch, cw, ch), new Vector2(0.5f, 0.5f), ppu);
        cache[key] = list;
        return list;
    }

    /// <summary>Cria um efeito de uma passada (ou em loop) na posição dada.</summary>
    public static GridSpriteAnimator Create(Texture2D tex, int h, int v, float fps, bool loop, float ppu, Vector3 position, int sortingOrder, int scaleX = 1)
    {
        var go = new GameObject("GridEffect_" + tex.name);
        go.transform.position = position;
        go.transform.localScale = new Vector3(scaleX < 0 ? -1f : 1f, 1f, 1f);
        var sr2 = go.AddComponent<SpriteRenderer>();
        sr2.sortingOrder = sortingOrder;
        var a = go.AddComponent<GridSpriteAnimator>();
        a.texture = tex; a.hframes = h; a.vframes = v; a.fps = fps; a.loop = loop; a.pixelsPerUnit = ppu;
        a.destroyOnEnd = !loop;
        return a;
    }

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
    }

    void Start()
    {
        if (texture == null) { enabled = false; return; }
        frames = Slice(texture, Mathf.Max(1, hframes), Mathf.Max(1, vframes), pixelsPerUnit);
        if (flipXChance > 0f) sr.flipX = Random.value <= flipXChance;
        if (flipYChance > 0f) sr.flipY = Random.value <= flipYChance;
        sr.sprite = frames[0];
    }

    void Update()
    {
        if (frames == null || frames.Length == 0) return;
        time += Time.deltaTime * fps;
        int f = (int)time;
        if (f >= frames.Length)
        {
            if (loop) { time %= frames.Length; f = (int)time; }
            else
            {
                if (destroyOnEnd) { Destroy(gameObject); return; }
                f = frames.Length - 1;
            }
        }
        sr.sprite = frames[f];
    }
}
