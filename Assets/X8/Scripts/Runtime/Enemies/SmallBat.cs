using System;
using UnityEngine;

/// <summary>
/// Morcego pequeno (SmallBat.tscn + AI + BeePatrol/BatPursuit/BatJump do Godot).
///
///  Patrulha : vai a pontos aleatórios a até 16 px da posição base (trajeto de 1 s, cortado após 0,1 s + 0..1 s).
///  Perseguição: quando o jogador entra na área de visão (204x173 px), voa a 80 px/s na direção dele com a
///               velocidade vertical oscilando; termina se o jogador ficar a mais de 200 px. Animação 1,5x mais rápida.
///  Pulo     : ao encostar no jogador, salta (200 px/s decaindo a 0 em 0,7 s, curva cúbica) e volta ao idle.
///  Dano     : encostar no jogador causa 1 de dano (o jogador tem a invulnerabilidade dele).
///  Vida     : 1. Ao morrer: som, explosões, 4 pedaços (bat_remains) e some. Não colide com cenário (como no original).
///
/// MONTAGEM:
///  - Objeto com SpriteRenderer + Animator (controller do sbat) num filho "Visual", e neste objeto:
///    Rigidbody2D (o script força Kinematic) + BoxCollider2D (27x31 px; o script força Is Trigger) + este script.
///  - Layer do morcego deve estar em Projectile.hitMask; playerMask = layer do jogador.
///  - Funciona com PlayerController2D / Projectile (IDamageable).
/// </summary>
[RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
public class SmallBat : MonoBehaviour, IDamageable, IRespawnable
{
    public enum State { Patrol, Pursuit, Jump, Dead }

    [Header("Escala")]
    public float pixelsPerUnit = 16f;

    [Header("Referências")]
    public Animator animator;                    // estados "idle" e "jump" (sbat.controller)
    public SpriteRenderer spriteRenderer;
    public Transform visual;                     // recebe o flip

    [Header("Vida / dano")]
    public float maxHealth = 1f;
    public float touchDamage = 1f;

    [Header("Visão")]
    public LayerMask playerMask;
    public Vector2 visionSizePixels = new Vector2(204f, 173f);
    public Vector2 visionOffsetPixels = new Vector2(0f, -1.5f);
    public bool requireOnScreen = true;

    [Header("Perseguição")]
    public float pursuitSpeed = 80f;
    public float pursuitStopDistance = 200f;
    public float pursuitAnimSpeed = 1.5f;

    [Header("Patrulha")]
    public int patrolArea = 16;
    public float patrolTravelTime = 1f;
    public float restDuration = 0.1f;

    [Header("Pulo")]
    public float jumpSpeed = 200f;
    public float jumpTime = 0.7f;

    [Header("Efeitos (opcionais)")]
    public Texture2D smokeTexture;               // small_smoke.png (3x2)
    public Vector2 smokeOffsetPixels = new Vector2(0f, 7f);
    public Texture2D explosionTexture;           // explosion.png   (4x4)
    public Texture2D remainsTexture;             // bat_remains.png (6x3)
    public int explosionCount = 5;
    public float explosionFps = 24f;
    public int sortingOrder = 11;

    [Header("Sons (opcionais)")]
    public AudioClip hitSound;                   // HIT.wav
    public AudioClip deathSound;                 // 56 - MMX - Enemy Death.wav
    public float hitDb = -6.832f;
    public float deathDb = -4.267f;

    [Header("Respawn")]
    public bool spawnAtStart = false;                // spawn_at_start do Godot (usado pelo EnemyRespawner)

    public bool IsAlive => Current != State.Dead;
    public bool SpawnAtStart => spawnAtStart;
    public event Action Died;

    public State Current { get; private set; } = State.Patrol;
    public int Facing { get; private set; } = -1;
    public float Health { get; private set; }
    public event Action<SmallBat> Killed;

    Rigidbody2D rb;
    BoxCollider2D body;
    AudioSource sfx;
    ParticleSystem trail;
    PlayerController2D target;

    float stateTime;
    Vector2 patrolCenter;
    Vector2 patrolFrom, patrolTo;
    float patrolTimer, restTime;

    // ================================================================== Unity
    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        body = GetComponent<BoxCollider2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.gravityScale = 0f;
        body.isTrigger = true;
        if (spriteRenderer == null && visual != null) spriteRenderer = visual.GetComponent<SpriteRenderer>();
        if (animator == null && visual != null) animator = visual.GetComponent<Animator>();

        sfx = gameObject.AddComponent<AudioSource>();
        sfx.playOnAwake = false;
        sfx.spatialBlend = 0f;

        Health = maxHealth;
        patrolCenter = transform.position;
        if (smokeTexture) trail = BuildTrail();
    }

    void Start()
    {
        ApplyFacing();
        BeginPatrolLeg();
    }

    void FixedUpdate()
    {
        if (Current == State.Dead) return;
        float dt = Time.fixedDeltaTime;
        stateTime += dt;
        FindTarget();

        switch (Current)
        {
            case State.Patrol:
                if (target != null && SeesTarget()) { StartPursuit(); break; }
                TickPatrol(dt);
                break;
            case State.Pursuit: TickPursuit(dt); break;
            case State.Jump: TickJump(dt); break;
        }
    }

    // ================================================================== Visão
    void FindTarget()
    {
        Vector2 c = (Vector2)transform.position + visionOffsetPixels / pixelsPerUnit;
        Collider2D hit = Physics2D.OverlapBox(c, visionSizePixels / pixelsPerUnit, 0f, playerMask);
        target = hit ? hit.GetComponentInParent<PlayerController2D>() : null;
        if (target != null && target.CurrentHealth <= 0f) target = null;
    }

    bool SeesTarget()
    {
        if (requireOnScreen && spriteRenderer != null && !spriteRenderer.isVisible) return false;
        return true;
    }

    // ================================================================== Patrulha (BeePatrol)
    void BeginPatrolLeg()
    {
        patrolFrom = transform.position;
        float a = patrolArea / pixelsPerUnit;
        // random_value() do original: (randi() % area) * 2 - area
        patrolTo = patrolCenter + new Vector2(RandomOffset(a), RandomOffset(a));
        Facing = patrolTo.x > patrolFrom.x ? 1 : -1;
        ApplyFacing();
        patrolTimer = 0f;
        restTime = restDuration + UnityEngine.Random.value;
        SetAnimation("idle", 1f);
    }

    float RandomOffset(float areaUnits)
    {
        int steps = Mathf.Max(1, patrolArea);
        return (UnityEngine.Random.Range(0, steps) * 2f - steps) / pixelsPerUnit;
    }

    // No original a habilidade termina quando timer > rest_time (0,1 s + 0..1 s), que pode ser ANTES do fim
    // do trajeto de 1 s: o movimento é cortado e uma nova perna começa de onde ele parou.
    void TickPatrol(float dt)
    {
        patrolTimer += dt;
        float t = Mathf.Clamp01(patrolTimer / patrolTravelTime);
        float e = t < 0.5f ? 2f * t * t : 1f - Mathf.Pow(-2f * t + 2f, 2f) / 2f;   // quad in-out
        rb.MovePosition(Vector2.Lerp(patrolFrom, patrolTo, e));
        if (patrolTimer > restTime) BeginPatrolLeg();
    }

    // ================================================================== Perseguição (BatPursuit)
    void StartPursuit()
    {
        SetState(State.Pursuit);
        SetAnimation("idle", pursuitAnimSpeed);
    }

    void TickPursuit(float dt)
    {
        if (target == null || Vector2.Distance(transform.position, target.transform.position) > pursuitStopDistance / pixelsPerUnit)
        {
            EndToPatrol();
            return;
        }
        Vector2 dir = ((Vector2)target.transform.position - (Vector2)transform.position).normalized;
        float wave = Mathf.Lerp(-0.25f, 1f, (Mathf.Cos(stateTime * 4f) + 1f) * 0.5f);   // oscilação vertical
        Vector2 v = new Vector2(pursuitSpeed * dir.x, pursuitSpeed * dir.y * wave) / pixelsPerUnit;
        rb.MovePosition(rb.position + v * dt);
    }

    // ================================================================== Pulo (BatJump)
    void StartJump()
    {
        SetState(State.Jump);
        SetAnimation("jump", 1f);
    }

    void TickJump(float dt)
    {
        float t = Mathf.Clamp01(stateTime / jumpTime);
        float e = t < 0.5f ? 4f * t * t * t : 1f - Mathf.Pow(-2f * t + 2f, 3f) / 2f;    // cúbica in-out
        float vy = jumpSpeed * (1f - e) / pixelsPerUnit;                                // sobe e desacelera até 0
        rb.MovePosition(rb.position + new Vector2(0f, vy * dt));
        if (stateTime > jumpTime) EndToPatrol();
    }

    void EndToPatrol()
    {
        patrolCenter = transform.position;               // update_patrol_position
        SetState(State.Patrol);
        BeginPatrolLeg();
    }

    void SetState(State s) { Current = s; stateTime = 0f; }

    // ================================================================== Toque no jogador
    void OnTriggerEnter2D(Collider2D other)
    {
        if (Current == State.Dead) return;
        var p = other.GetComponentInParent<PlayerController2D>();
        if (p == null || p.CurrentHealth <= 0f) return;
        if (Current != State.Jump) StartJump();
    }

    void OnTriggerStay2D(Collider2D other)
    {
        if (Current == State.Dead) return;
        var p = other.GetComponentInParent<PlayerController2D>();
        if (p != null) p.TakeDamage(touchDamage, transform.position);   // a invulnerabilidade do jogador evita repetir
    }

    // ================================================================== Dano / morte
    public void TakeDamage(float amount, Vector2 sourcePosition)
    {
        if (Current == State.Dead) return;
        Health -= amount;
        PlayClip(hitSound, hitDb);
        if (Health <= 0f) Die();
    }

    void Die()
    {
        Current = State.Dead;
        body.enabled = false;
        if (visual) visual.gameObject.SetActive(false); else if (spriteRenderer) spriteRenderer.enabled = false;
        if (trail) trail.Stop(true, ParticleSystemStopBehavior.StopEmitting);

        PlayClip(deathSound, deathDb);
        SpawnExplosions();
        SpawnRemains();
        Killed?.Invoke(this);
        Died?.Invoke();
        Destroy(gameObject, 2.5f);
    }

    void SpawnExplosions()
    {
        if (!explosionTexture) return;
        for (int i = 0; i < explosionCount; i++)
        {
            Vector2 off = UnityEngine.Random.insideUnitCircle * (25f / pixelsPerUnit);       // raio 25 px
            GridSpriteAnimator.Create(explosionTexture, 4, 4, explosionFps, false, pixelsPerUnit,
                transform.position + (Vector3)off, sortingOrder + 2, 1);
        }
    }

    void SpawnRemains()
    {
        if (!remainsTexture) return;
        var frames = GridSpriteAnimator.Slice(remainsTexture, 6, 3, pixelsPerUnit);
        for (int i = 0; i < 4; i++)
        {
            float angle = (90f + UnityEngine.Random.Range(-45f, 45f)) * Mathf.Deg2Rad;              // para cima, espalhando
            float speed = 400f * (1f - UnityEngine.Random.value * 0.69f) / pixelsPerUnit;
            Vector2 vel = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * speed;
            FlyingPiece.Spawn(frames[UnityEngine.Random.Range(0, frames.Length)], transform.position, vel,
                800f / pixelsPerUnit, 2f, sortingOrder + 3);
        }
    }

    // ================================================================== Visual / áudio
    void ApplyFacing()
    {
        if (!visual) return;
        Vector3 s = visual.localScale;
        s.x = Mathf.Abs(s.x) * Facing * -1f;             // o sbat é desenhado olhando para a esquerda (flip_h no Godot)
        visual.localScale = s;
    }

    void SetAnimation(string state, float speed)
    {
        if (animator == null) return;
        animator.speed = speed;
        int hash = Animator.StringToHash(state);
        if (animator.HasState(0, hash)) animator.Play(hash, 0, 0f);
    }

    void PlayClip(AudioClip clip, float db)
    {
        if (clip == null) return;
        sfx.PlayOneShot(clip, Mathf.Clamp01(Mathf.Pow(10f, db / 20f)));
    }

    ParticleSystem BuildTrail()
    {
        var go = new GameObject("Trail");
        go.transform.SetParent(transform, false);
        go.transform.localPosition = new Vector3(smokeOffsetPixels.x / pixelsPerUnit, smokeOffsetPixels.y / pixelsPerUnit, 0f);
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.loop = true; main.duration = 1f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.75f * 0.67f, 0.75f);   // lifetime_randomness 0.33
        main.startSpeed = 0f;
        main.startSize = (smokeTexture.width / 3f) / pixelsPerUnit;
        main.startColor = new Color(0.9725f, 0.9725f, 0.9725f, 1f);
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 8;

        var em = ps.emission; em.rateOverTime = 3f / 0.75f;                          // 3 partículas, 0,75 s
        var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Box; shape.scale = new Vector3(2f / pixelsPerUnit, 2f / pixelsPerUnit, 0f);

        var sheet = ps.textureSheetAnimation;
        sheet.enabled = true; sheet.mode = ParticleSystemAnimationMode.Grid;
        sheet.numTilesX = 3; sheet.numTilesY = 2; sheet.animation = ParticleSystemAnimationType.WholeSheet; sheet.cycleCount = 1;

        var r = go.GetComponent<ParticleSystemRenderer>();
        r.sortingOrder = sortingOrder - 1;
        smokeTexture.filterMode = FilterMode.Point;
        r.material = new Material(Shader.Find("Sprites/Default")) { mainTexture = smokeTexture };
        ps.Play();
        return ps;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireCube((Vector2)transform.position + visionOffsetPixels / pixelsPerUnit, visionSizePixels / pixelsPerUnit);
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, pursuitStopDistance / pixelsPerUnit);
    }
}
