using System.Collections;
using UnityEngine;

/// <summary>Porte de PhysicsParticle.gd: estilhaço com Rigidbody2D, quadro/rotação aleatórios, some depois de N quiques.</summary>
[RequireComponent(typeof(Rigidbody2D))]
public class X8PhysicsParticle : MonoBehaviour
{
    public Sprite[] frames;               // number_of_frames
    public int maxBounces = 2;
    public SpriteRenderer spriteRenderer;
    bool falling; int bounces; Rigidbody2D rb;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        if (!spriteRenderer) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        if (frames != null && frames.Length > 0) spriteRenderer.sprite = frames[Random.Range(0, frames.Length)];
        maxBounces += Random.Range(0, 2);
        spriteRenderer.transform.Rotate(0f, 0f, -Random.value * 3.2f * Mathf.Rad2Deg);
    }

    void Update()
    {
        if (bounces >= maxBounces) { Destroy(gameObject); return; }
        float vy = rb.linearVelocity.y;                      // Unity: y para cima (Godot: invertido)
        if (!falling && vy < 0f) falling = true;
        if (falling && vy > 0f) { falling = false; bounces++; }
    }
}

/// <summary>Porte de "Player Death.gd" (XDeathParticle): duas rodadas de partículas, a 2ª 0,45 s depois.</summary>
public class X8DeathParticle : MonoBehaviour
{
    public ParticleSystem[] firstRound, secondRound;
    public float secondRoundDelay = 0.45f;
    float delay;

    public void Emit()
    {
        foreach (var p in firstRound) p.Play();
        delay = secondRoundDelay;
    }

    void Update()
    {
        if (delay > 0f) { delay -= Time.deltaTime; if (delay <= 0f) { foreach (var p in secondRound) p.Play(); delay = 0f; } }
    }
}

/// <summary>Porte de Remains.gd: emite os restos e se destrói em 2 s.</summary>
public class X8Remains : MonoBehaviour
{
    public ParticleSystem remains;       // "remains_particles"
    public void StartRemains()
    {
        var self = GetComponent<ParticleSystem>(); if (self) self.Play();
        if (remains) remains.Play();
        Destroy(gameObject, 2f);
    }
}

/// <summary>Porte de ShatterSprite.gd: usa o recorte (16,16,16,48) px da textura, girado 15°.</summary>
public class X8ShatterSprite : MonoBehaviour
{
    public Texture2D texture;
    public Rect regionPx = new Rect(16, 16, 16, 48);     // coordenadas do Godot (origem no topo)
    public float pixelsPerUnit = 16f;

    void Start()
    {
        var sr = GetComponent<SpriteRenderer>();
        if (texture)
        {
            var r = new Rect(regionPx.x, texture.height - regionPx.y - regionPx.height, regionPx.width, regionPx.height);
            sr.sprite = Sprite.Create(texture, r, new Vector2(0.5f, 0.5f), pixelsPerUnit);
        }
        transform.rotation = Quaternion.Euler(0f, 0f, -15f);
    }
}

/// <summary>Porte de rotation_particle_disabler.gd: some durante a rotação de fase e volta no fim.</summary>
public class X8RotationParticleDisabler : MonoBehaviour
{
    ParticleSystem ps; ParticleSystemRenderer psr;
    void Awake() { ps = GetComponent<ParticleSystem>(); psr = GetComponent<ParticleSystemRenderer>(); }
    void OnEnable() { X8GameEvents.StageRotate += OnRotate; X8GameEvents.StageRotateEnd += OnRotateEnd; }
    void OnDisable() { X8GameEvents.StageRotate -= OnRotate; X8GameEvents.StageRotateEnd -= OnRotateEnd; }

    void OnRotate() { StopAllCoroutines(); StartCoroutine(Fade(0f)); if (ps && ps.isEmitting) { ps.Clear(); ps.Play(); } }
    void OnRotateEnd() { StopAllCoroutines(); StartCoroutine(Fade(1f)); }

    IEnumerator Fade(float target)
    {
        if (!psr) yield break;
        var m = psr.material; Color c = m.color; float a0 = c.a;
        for (float t = 0f; t < 0.25f; t += Time.unscaledDeltaTime) { c.a = Mathf.Lerp(a0, target, t / 0.25f); m.color = c; yield return null; }
        c.a = target; m.color = c;
    }
}

/// <summary>
/// Porte de ParticleCache.gd. Na Unity o "engasgo" vem da compilação de shaders: arraste uma ShaderVariantCollection
/// (Project Settings > Graphics > Save to asset) e/ou prefabs de partículas para aquecer no início. Evento Finished.
/// </summary>
public class X8ParticleCache : MonoBehaviour
{
    public ShaderVariantCollection variants;
    public GameObject[] warmupPrefabs;
    public bool Compiled { get; private set; }
    public event System.Action Finished;

    IEnumerator Start()
    {
        if (variants) variants.WarmUp();
        var created = new System.Collections.Generic.List<GameObject>();
        var cam = Camera.main; Vector3 at = cam ? cam.transform.position : Vector3.zero; at.z = 0f;
        foreach (var p in warmupPrefabs) if (p) created.Add(Instantiate(p, at, Quaternion.identity));
        yield return null; yield return null;
        foreach (var c in created) if (c) Destroy(c);
        Compiled = true;
        Debug.Log("Cache: Finished Caching. " + created.Count + " prefabs.");
        Finished?.Invoke();
    }
}
