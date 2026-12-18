using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// Porte de CrystalBouncerCharged.gd: a parede de cristal. Estágios (o timer zera a cada estágio):
/// 0 "start" + plataforma cresce em 0,16 s (dano de 0,042 a 0,126 s) -> 1 (0,13 s) -> 2 (1,4 s, vira "loop") ->
/// 3 (dura 'duration' = 5 s) -> 4 "shatter" (1 s) -> quebra. Quebra antes se esmagar o jogador contra a parede
/// (jogador do lado da parede a menos de 32 px) ou se o teto for baixo.
/// Prefab: raiz com Collider2D (trigger de dano 25x70 em (0,+32 px)); filho 'platform' com BoxCollider2D sólido (22x59 em (0,+27,5 px));
/// SpriteRenderer+Animator (estados start/loop/shatter); ParticleSystem 'remains'; AudioSources. Ponha 'platform' numa camada
/// que o jogador colide (a do cenário).
/// Não ported (cena do chefe): CrystalWall.gd/SolidPhaser.gd -> Etapa 7 (EnemyCrystalWall).
/// </summary>
public class X8CrystalWall : X8PlayerProjectile
{
    public static event Action<X8CrystalWall> Created;                    // Event "crystal_wall_created"
    /// <summary>const destroyer := true (usado por espinhos destrutíveis etc. nas etapas seguintes).</summary>
    public bool IsDestroyer => true;

    [Header("Crystal Wall")]
    public float duration = 5f;
    public Collider2D platform;                                            // plataforma sólida
    public Animator animator;
    public ParticleSystem remains;
    public AudioSource appearSound, breakSound;
    public LayerMask playerMask = ~0;
    public float crushDistancePx = 32f;

    int stage;
    bool shattered, grounded;
    int playerDirection;
    readonly RaycastHit2D[] hits = new RaycastHit2D[8];
    Collider2D damageCol;

    static readonly Vector2[] ceilingOrigins = { new Vector2(0, 12), new Vector2(-15, 12), new Vector2(15, 12) };

    protected override void Awake()
    {
        base.Awake();
        popInTime = float.PositiveInfinity;                    // a parede controla a própria visibilidade
        damageCol = GetComponent<Collider2D>();
        if (platform) platform.enabled = false;
        if (damageCol) damageCol.enabled = false;
    }

    protected override void OnSetup()
    {
        if (rend) rend.enabled = true;                         // a parede aparece na hora (o "start" é a animação)
        Created?.Invoke(this);
    }

    protected override void OnPopIn() { }

    protected override void EnableDamage() { if (damageCol) damageCol.enabled = true; }
    protected override void DisableDamage() { if (damageCol) damageCol.enabled = false; }

    protected override void OnUpdate(float dt)
    {
        if (!active) return;
        DetectPlayer();
        BreakIfCrushingPlayer();
        BreakIfLowCeiling();
        Gravity(dt);

        if (stage == 0)
        {
            Play("start");
            if (appearSound) appearSound.Play();
            ActivateCollider();
            StartCoroutine(DamageWindow());
            Next();
        }
        else if (stage == 1 && timer > 0.13f) Next();
        else if (stage == 2 && timer > 1.4f) { Play("loop"); Next(); }
        else if (stage == 3 && timer > duration) { Shatter(); Next(); }
        else if (stage == 4 && timer > 1f) BreakCrystal();
    }

    void Next() { stage++; timer = 0f; }

    IEnumerator DamageWindow()
    {
        yield return new WaitForSeconds(0.042f);
        if (active) EnableDamage();
        yield return new WaitForSeconds(0.126f - 0.042f);
        DisableDamage();
    }

    void ActivateCollider()
    {
        if (!platform) return;
        platform.enabled = true;
        StartCoroutine(GrowPlatform());
    }

    IEnumerator GrowPlatform()
    {
        var t = platform.transform;
        for (float e = 0f; e < 0.16f; e += Time.deltaTime)
        {
            var s = t.localScale; s.x = Mathf.Clamp01(e / 0.16f); t.localScale = s;
            yield return null;
        }
        var f = t.localScale; f.x = 1f; t.localScale = f;
    }

    void Play(string state) { if (animator) animator.Play(state, 0, 0f); }

    void Shatter()
    {
        if (shattered) return;
        shattered = true;
        Play("shatter");
        if (breakSound) { breakSound.pitch = 1.85f; breakSound.Play(); }
    }

    void BreakCrystal()
    {
        if (!active) return;
        if (platform) platform.enabled = false;
        if (rend) rend.enabled = false;
        if (remains) remains.Play();
        Destroy(gameObject, 2f);
        Deactivate();
        DisableDamage();
        if (breakSound) { breakSound.pitch = 1f; breakSound.Play(); }
        stage = 6;
    }

    // ---------------------------------------------------------------- checagens
    float Px => 1f / ppu;

    bool Cast(Vector2 originPx, Vector2 dirUnity, float distPx, out RaycastHit2D hit)
    {
        Vector2 o = (Vector2)transform.position + originPx * Px;
        int n = Physics2D.RaycastNonAlloc(o, dirUnity, hits, distPx * Px, groundMask);
        hit = default; float best = float.MaxValue; bool found = false;
        for (int i = 0; i < n; i++)
        {
            if (hits[i].collider.transform.IsChildOf(transform)) continue;       // ignora a própria parede
            if (hits[i].distance < best) { best = hits[i].distance; hit = hits[i]; found = true; }
        }
        return found;
    }

    bool WallLeft(out RaycastHit2D h) => Cast(new Vector2(-11f, 15f), Vector2.left, 50f, out h);
    bool WallRight(out RaycastHit2D h) => Cast(new Vector2(11f, 15f), Vector2.right, 50f, out h);

    void DetectPlayer()
    {
        // playerDetector_left/right: áreas 34x64 px em (-17,+27) e (+17,+27)
        playerDirection = 0;
        if (HasPlayerIn(new Vector2(-17f, 27f))) playerDirection = -1;
        else if (HasPlayerIn(new Vector2(17f, 27f))) playerDirection = 1;
    }

    bool HasPlayerIn(Vector2 centerPx)
    {
        var pl = X8GameManager.Player;
        if (!pl) return false;
        Vector2 c = (Vector2)transform.position + centerPx * Px;
        foreach (var col in Physics2D.OverlapBoxAll(c, new Vector2(34f, 64f) * Px, 0f, playerMask))
            if (col.GetComponentInParent<PlayerController2D>() == pl) return true;
        return false;
    }

    void BreakIfCrushingPlayer()
    {
        if (stage > 4 || playerDirection == 0) return;
        RaycastHit2D h;
        if (WallLeft(out h)) { if (playerDirection == -1 && Mathf.Abs(transform.position.x - h.point.x) * ppu <= crushDistancePx) BreakCrystal(); }
        else if (WallRight(out h)) { if (playerDirection == 1 && Mathf.Abs(transform.position.x - h.point.x) * ppu <= crushDistancePx) BreakCrystal(); }
    }

    void BreakIfLowCeiling()
    {
        if (stage > 4) return;
        RaycastHit2D h;
        foreach (var o in ceilingOrigins)
            if (Cast(o, Vector2.up, 50f, out h)) { BreakCrystal(); return; }
    }

    void Gravity(float dt)
    {
        ProcessGravity(dt);
        float fall = Mathf.Max(0f, -X8Actor.PxToUnity(velocityPx).y * dt);
        RaycastHit2D h;
        Vector2 o = (Vector2)transform.position + Vector2.up * 0.05f;
        int n = Physics2D.RaycastNonAlloc(o, Vector2.down, hits, 0.1f + fall, groundMask);
        float best = float.MaxValue; h = default; bool found = false;
        for (int i = 0; i < n; i++)
        {
            if (hits[i].collider.transform.IsChildOf(transform)) continue;
            if (hits[i].distance < best) { best = hits[i].distance; h = hits[i]; found = true; }
        }
        grounded = found;
        if (found) { transform.position = new Vector3(transform.position.x, h.point.y, transform.position.z); velocityPx.y = 0f; }
    }

    // _OnHit / _OnDeflect não fazem nada; sair da tela destrói (GenericProjectile._OnScreenExit)
    protected override void OnHit(float hp) { }
    protected override void OnDeflect() { }
    public override void Deflect(GameObject by) { }
    protected override void OnScreenExit() { DestroyProjectile(); }
}
