using System;
using UnityEngine;

/// <summary>
/// Porte de Actor.gd (KinematicBody2D). Base de inimigos, chefes e projéteis "com corpo".
///
/// CONVENÇÃO IMPORTANTE: a API de velocidade usa os NÚMEROS DO GODOT — pixels/s e y PARA BAIXO
/// (gravidade 900, queda máx 375, jump_velocity 320 = pra cima = negativo). Assim o código das
/// habilidades se traduz linha a linha. A conversão para Unity (unidades, y para cima) acontece
/// só dentro de ApplyVelocity()/ReadBack(). Use PxToUnity() para offsets locais.
///
/// Requisitos no GameObject: Rigidbody2D (Dynamic, gravityScale 0, freeze rotation) + Collider2D principal.
/// Opcional: SpriteRenderer + Animator em 'sprite' (o "animatedSprite" do Godot).
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class X8Actor : MonoBehaviour, IDamageable
{
    public const float Gravity = 900f;
    public const float MaximumFallVelocity = 375f;

    [Header("Actor")]
    public bool debugLogs;
    public bool active = true;
    public float maxHealth = 32f;
    [Tooltip("Filho com SpriteRenderer + Animator (animatedSprite). Se vazio, procura nos filhos.")]
    public Transform sprite;
    [Tooltip("Camadas que contam como chão/parede.")]
    public LayerMask groundMask = ~0;

    [HideInInspector] public float currentHealth;
    [HideInInspector] public Vector2 velocity, bonusVelocity, finalVelocity;   // px/s, y para baixo
    [HideInInspector] public Vector2 direction;
    [HideInInspector] public bool facingRight = true;
    [HideInInspector] public float invulnerability;
    [HideInInspector] public readonly System.Collections.Generic.List<string> toggleableInvulnerabilities = new System.Collections.Generic.List<string>();
    [HideInInspector] public float timeSinceOnFloor;
    bool emittedZeroHealth;
    float conveyorBeltSpeed;

    public Rigidbody2D Body { get; private set; }
    public Collider2D Col { get; private set; }
    public SpriteRenderer Renderer { get; private set; }
    public Animator Anim { get; private set; }

    // sinais
    public event Action<float, object> Damaged;        // damage(value, inflicter) — QUEM ouve reduz a vida
    public event Action ZeroHealth;
    public event Action Death;
    public event Action<int> NewDirection;

    // contatos (calculados no início de cada FixedUpdate, refletem a física anterior = move_and_slide)
    public bool IsOnFloor { get; private set; }
    public bool IsOnCeiling { get; private set; }
    public bool IsOnWall { get; private set; }
    public Vector2 FloorVelocity { get; private set; }     // px/s Godot (plataformas móveis com Rigidbody2D)

    readonly RaycastHit2D[] hits = new RaycastHit2D[8];
    ContactFilter2D filter;
    bool movedLastStep;

    public static Vector2 PxToUnity(Vector2 godotPx) => new Vector2(godotPx.x, -godotPx.y) / X8Tools.PPU;
    public static float PxToUnityY(float godotPxY) => -godotPxY / X8Tools.PPU;

    // ------------------------------------------------------------------ ciclo de vida
    protected virtual void Awake()
    {
        Body = GetComponent<Rigidbody2D>();
        Body.gravityScale = 0f; Body.freezeRotation = true;
        Col = GetComponent<Collider2D>();
        if (!sprite) { var r = GetComponentInChildren<SpriteRenderer>(); if (r) sprite = r.transform; }
        if (sprite) { Renderer = sprite.GetComponent<SpriteRenderer>(); Anim = sprite.GetComponent<Animator>(); }
        if (!Anim) Anim = GetComponentInChildren<Animator>();
        currentHealth = maxHealth;
        filter = new ContactFilter2D { useLayerMask = true, layerMask = groundMask, useTriggers = false };
    }

    /// <summary>Equivale a animatedSprite.visible.</summary>
    public bool Visible { get => Renderer ? Renderer.enabled : true; set { if (Renderer) Renderer.enabled = value; } }

    protected virtual void FixedUpdate()
    {
        if (GamePause.IsPaused) return;
        float dt = Time.fixedDeltaTime;
        UpdateContacts(dt);
        ProcessInvulnerability(dt);
        ProcessMovement();
        ProcessZeroHealth();
        PhysicsProcess(dt);           // equivalente ao _physics_process das subclasses (AbilityUser, Enemy...)
    }

    /// <summary>Ganchos das subclasses (rodam DEPOIS do movimento, como no Godot). Chame base.PhysicsProcess.</summary>
    protected virtual void PhysicsProcess(float dt) { }

    void LateUpdate() { UpdateFacingDirection(); }

    // ------------------------------------------------------------------ física
    void UpdateContacts(float dt)
    {
        IsOnFloor = IsOnCeiling = IsOnWall = false; FloorVelocity = Vector2.zero;
        if (!Col) return;
        int n = Col.Cast(Vector2.down, filter, hits, 0.04f);
        for (int i = 0; i < n; i++)
            if (hits[i].normal.y > 0.7f)
            {
                IsOnFloor = true;
                if (hits[i].rigidbody) FloorVelocity = new Vector2(hits[i].rigidbody.linearVelocity.x, -hits[i].rigidbody.linearVelocity.y) * X8Tools.PPU;
            }
        n = Col.Cast(Vector2.up, filter, hits, 0.04f);
        for (int i = 0; i < n; i++) if (hits[i].normal.y < -0.7f) IsOnCeiling = true;
        IsOnWall = WallSide() != 0;

        if (IsOnFloor) timeSinceOnFloor = 0f; else timeSinceOnFloor += dt;
    }

    /// <summary>-1 esquerda, 1 direita, 0 nenhuma (is_colliding_with_wall).</summary>
    public int WallSide(float reachPx = 1f)
    {
        if (!Col) return 0;
        float d = reachPx / X8Tools.PPU;
        int n = Col.Cast(Vector2.right, filter, hits, d);
        for (int i = 0; i < n; i++) if (Mathf.Abs(hits[i].normal.x + 1f) < 0.25f) return 1;
        n = Col.Cast(Vector2.left, filter, hits, d);
        for (int i = 0; i < n; i++) if (Mathf.Abs(hits[i].normal.x - 1f) < 0.25f) return -1;
        return 0;
    }
    public int IsCollidingWithWall() => WallSide(1f);
    public int IsInReachForWalljump() => WallSide(3f);

    void ProcessMovement()
    {
        if (!Visible) return;
        // equivalente a "velocity.y = final_velocity.y" depois do move_and_slide: lê o que a física realmente deixou
        if (movedLastStep) { velocity.y = -Body.linearVelocity.y * X8Tools.PPU; }
        finalVelocity = velocity + bonusVelocity;
        ApplyVelocity(finalVelocity);
        movedLastStep = true;
    }

    void ApplyVelocity(Vector2 godotPx) => Body.linearVelocity = PxToUnity(godotPx);

    void ProcessZeroHealth() { if (!HasHealth && !emittedZeroHealth) EmitZeroHealth(); }

    // ------------------------------------------------------------------ direção
    public void UpdateFacingDirection()
    {
        if (!Visible) return;
        if (direction.x < 0) facingRight = false; else if (direction.x >= 0) facingRight = true;
        if (sprite && !Mathf.Approximately(Mathf.Sign(sprite.localScale.x), GetFacingDirection()))
        {
            var s = sprite.localScale; s.x = Mathf.Abs(s.x) * GetFacingDirection(); sprite.localScale = s;
        }
    }
    public void SpawnerSetDirection(int dir, bool update = false) => SetDirection(dir, true);
    public virtual void SetDirection(int dir, bool update = false)
    {
        direction.x = dir; NewDirection?.Invoke(dir);
        if (update) UpdateFacingDirection();
    }
    public int GetFacingDirection() => facingRight ? 1 : -1;
    public float GetDirection() => direction.x;

    // ------------------------------------------------------------------ vida / invulnerabilidade
    public virtual float Damage(float value, object inflicter = null)
    {
        if (!IsInvulnerable()) Damaged?.Invoke(value, inflicter);
        return currentHealth;
    }
    /// <summary>IDamageable (tiros/hitboxes do lado Unity). Equivale a damage(value, null).</summary>
    public void TakeDamage(float amount, Vector2 sourcePosition) => Damage(amount, null);
    public void ReduceHealth(float v) => currentHealth -= v;
    public void RecoverHealth(float v) { if (currentHealth < maxHealth) currentHealth += v; }
    public virtual bool IsInvulnerable() => invulnerability > 0f || toggleableInvulnerabilities.Count > 0;
    public virtual void AddInvulnerability(string name) => toggleableInvulnerabilities.Add(name);
    public virtual void RemoveInvulnerability(string name) => toggleableInvulnerabilities.Remove(name);
    public void SetInvulnerability(float time) { if (time > 0f) invulnerability = time; }
    void ProcessInvulnerability(float dt) { if (invulnerability > 0f) invulnerability -= dt; }
    public bool IsMaxHealth => currentHealth >= maxHealth;
    public bool HasHealth => currentHealth > 0f;
    public bool IsLowHealth() => currentHealth - 1f < maxHealth / 4f;
    public void EmitZeroHealth() { if (!emittedZeroHealth) { ZeroHealth?.Invoke(); emittedZeroHealth = true; } }
    protected void RaiseDeath() => Death?.Invoke();
    public bool HasJustBeenOnFloor(float leeway) => IsOnFloor || timeSinceOnFloor < leeway;

    // ------------------------------------------------------------------ velocidades (API do Godot)
    public float GetConveyorBeltSpeed() => conveyorBeltSpeed;
    public void AddConveyorBeltSpeed(float s) => conveyorBeltSpeed += s;
    public void ReduceConveyorBeltSpeed(float s) => conveyorBeltSpeed -= s;

    public float GetActualHorizontalSpeed() => finalVelocity.x;
    public void SetHorizontalSpeed(float s) => velocity.x = s;
    public void AddHorizontalSpeed(float s) => velocity.x += s;
    public void SetBonusHorizontalSpeed(float s) => bonusVelocity.x = s;
    public float GetBonusHorizontalSpeed() => bonusVelocity.x;
    public float GetHorizontalSpeed() => velocity.x;
    public float GetVerticalSpeed() => velocity.y;
    public float GetActualVerticalSpeed() => finalVelocity.y;
    public void AddVerticalSpeed(float s) => velocity.y += s;
    public void SetVerticalSpeed(float s, bool floorSnap = true) { velocity.y = s; }   // sem snap: o Rigidbody2D já cola no chão
    public void EnableFloorSnap() { }
    public void ReduceFloorSnap(float snap = 1f) { }
    public void DisableFloorSnap() { }
    public bool IsSnappedToFloor => IsOnFloor;
    public Vector2 GetFloorVelocity() => FloorVelocity;

    public void StopAllMovement()
    {
        velocity = bonusVelocity = finalVelocity = Vector2.zero;
        if (Body) Body.linearVelocity = Vector2.zero;
    }

    public virtual void DestroyActor() { Destroy(gameObject); }

    protected void Log(object msg)
    {
        if (debugLogs) Debug.Log($"{(transform.parent ? transform.parent.name : "")}.{name}: {msg}", this);
    }
}
