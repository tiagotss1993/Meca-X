using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Porte de GenericProjectile + SimplePlayerProjectile: base dos projéteis das armas dos chefes.
/// Herda de Projectile (assim o WeaponSwitcher/BossWeapon instancia direto). Velocidade em px/s com y PARA BAIXO
/// (números do Godot), convertida na hora de mover. Prefab: SpriteRenderer(+Animator) + Collider2D (Is Trigger)
/// + Rigidbody2D cinemático (criado sozinho) + este script. Ajuste hitMask (inimigos) e groundMask (cenário).
/// </summary>
public class X8PlayerProjectile : Projectile, IX8Deflectable
{
    [Header("Player Projectile")]
    public bool breakGuards;
    public float popInTime = 0.048f;
    public LayerMask groundMask;
    public Transform sprite;                              // visual (animatedSprite); se vazio usa o primeiro SpriteRenderer
    public bool BreakGuards => breakGuards;

    [HideInInspector] public Vector2 velocityPx;          // px/s, y para baixo
    protected float timer;
    protected int attackStage;
    protected bool ending;
    protected bool active = true;
    protected SpriteRenderer rend;
    protected Animator anim;
    protected readonly List<Collider2D> overlapping = new List<Collider2D>();
    bool wasVisible;
    public bool HasHitScenery { get; protected set; }
    public int Facing => direction;

    protected override void Awake()
    {
        base.Awake();
        rend = sprite ? sprite.GetComponent<SpriteRenderer>() : GetComponentInChildren<SpriteRenderer>();
        anim = GetComponentInChildren<Animator>();
    }

    public override void Launch(int dir, float pixelsPerUnit)
    {
        direction = dir >= 0 ? 1 : -1; ppu = pixelsPerUnit;
        var tr = sprite ? sprite : (rend ? rend.transform : transform);
        var s = tr.localScale; s.x = Mathf.Abs(s.x) * direction; tr.localScale = s;
        if (rend) rend.enabled = false;                    // _Setup: some até o pop-in
        OnSetup();
    }

    protected virtual void OnSetup() { }

    protected override void FixedUpdate()
    {
        if (GamePause.IsPaused) { SetBodyVelocity(Vector2.zero); return; }
        float dt = Time.fixedDeltaTime;
        timer += dt;
        PopIn();
        if (ending && timer > 1f) { DestroyProjectile(); return; }
        HandleScreen();
        OnUpdate(dt);
        SetBodyVelocity(velocityPx);
    }

    void SetBodyVelocity(Vector2 godotPx)
    {
        Vector2 v = X8Actor.PxToUnity(godotPx);
#if UNITY_6000_0_OR_NEWER
        rb.linearVelocity = v;
#else
        rb.velocity = v;
#endif
    }

    void PopIn() { if (rend && !rend.enabled && timer > popInTime && !ending) { rend.enabled = true; OnPopIn(); } }
    protected virtual void OnPopIn() { }
    protected virtual void OnUpdate(float dt) { }

    void HandleScreen()
    {
        if (!rend) return;
        bool vis = rend.isVisible;
        if (vis) wasVisible = true;
        else if (wasVisible && !ending) OnScreenExit();
    }
    protected virtual void OnScreenExit() { ending = true; timer = 0f; }

    // ------------------------------------------------------------------ colisão
    protected override void OnTriggerEnter2D(Collider2D other)
    {
        int bit = 1 << other.gameObject.layer;
        if ((groundMask.value & bit) != 0) { HasHitScenery = true; OnHitScenery(other); return; }
        if ((hitMask.value & bit) == 0 || !active) return;
        if (!overlapping.Contains(other)) overlapping.Add(other);
        HitTarget(other);
    }

    protected virtual void OnTriggerExit2D(Collider2D other) { overlapping.Remove(other); LeaveTarget(other); }
    protected virtual void OnHitScenery(Collider2D ground) { }
    protected virtual void LeaveTarget(Collider2D other) { }

    protected virtual void HitTarget(Collider2D other)
    {
        float hp = DamageTarget(other);
        OnHit(hp);
    }

    /// <summary>_DamageTarget: devolve vida restante do alvo.</summary>
    protected virtual float DamageTarget(Collider2D other)
    {
        var a = other.GetComponentInParent<X8Actor>();
        if (a) return a.Damage(damage, this);
        other.GetComponentInParent<IDamageable>()?.TakeDamage(damage, transform.position);
        return 0f;
    }

    protected virtual void OnHit(float targetRemainingHp) { DisableVisuals(); }

    // ------------------------------------------------------------------ deflect
    public virtual void Deflect(GameObject by) { OnDeflect(); }
    protected virtual void OnDeflect() { DisableVisuals(); Stop(); }

    // ------------------------------------------------------------------ utilidades
    protected void Stop() { velocityPx = Vector2.zero; }

    protected virtual void DisableVisuals()
    {
        ending = true; timer = 0f; Stop();
        if (rend) rend.enabled = false;
        DisableDamage();
    }

    protected void EnableVisuals() { if (rend) rend.enabled = true; }

    protected virtual void EnableDamage() { foreach (var c in GetComponentsInChildren<Collider2D>()) if (c.isTrigger) c.enabled = true; }
    protected virtual void DisableDamage() { foreach (var c in GetComponentsInChildren<Collider2D>()) if (c.isTrigger) c.enabled = false; }

    protected void NextAttackStage() { attackStage++; timer = 0f; }
    protected void Deactivate() { active = false; }

    protected void ProcessGravity(float dt, float gravity = 900f, float maxFall = 400f)
    {
        velocityPx.y += gravity * dt; if (velocityPx.y > maxFall) velocityPx.y = maxFall;
    }

    /// <summary>Direção (Godot, y para baixo) de 'from' até 'to'.</summary>
    protected static Vector2 AngleBetween(Transform to, Transform from)
    {
        Vector2 d = (to.position - from.position); d.Normalize(); return new Vector2(d.x, -d.y);
    }

    /// <summary>Gira o sprite para a direção da velocidade (set_rotation(Vector2(vx,vy).angle())).</summary>
    protected void RotateToVelocity()
    {
        float a = Mathf.Atan2(velocityPx.y, velocityPx.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(0f, 0f, -a);
    }

    public void DestroyProjectile() { if (this) Destroy(gameObject); }
}
