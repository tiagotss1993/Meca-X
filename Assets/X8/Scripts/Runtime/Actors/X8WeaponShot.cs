using System;
using UnityEngine;

/// <summary>
/// Porte de WeaponShot.gd (Actor): tiros de armas com partícula de impacto. Base das armas dos chefes (Etapa 3).
/// O tiro básico do X (Lemon) já existe como Projectile.cs; use este para os projéteis que seguem a lógica do Godot.
/// </summary>
public class X8WeaponShot : X8Actor
{
    public enum Team { Player, Enemy }

    [Header("Weapon Shot")]
    public Team team = Team.Player;
    public float damage = 1f, damageToBosses = 1f, damageToWeakness = 1f;
    public float horizontalVelocity = 360f;               // px/s
    public int verticalPositionRange = 1;                  // px
    public float timeOutsideScreen = 0.4f;
    public AudioClip fireSound, hitSound;
    public bool breakGuards;
    public AudioSource audioSource;
    public X8SpriteEffect hitParticle;                     // "Hit Particle"
    public ParticleSystem trailParticles;                  // "particles2D"

    [HideInInspector] public int facingDirection = 1;
    float countdownToDestruction, timerSinceSpawn, originalPitch = 1f;
    bool emittedHitParticle;
    IX8Deactivatable damageOnTouch;

    public event Action Hit;
    public event Action ProjectileStarted;
    public event Action<X8WeaponShot> ProjectileEnd;

    protected override void Awake()
    {
        base.Awake();
        if (!audioSource) audioSource = GetComponentInChildren<AudioSource>();
        damageOnTouch = GetComponentInChildren<IX8Deactivatable>();
    }

    void OnEnable() { X8GameEvents.DisableUnneededObjects += DisableVisualAndMechanics; }
    void OnDisable() { X8GameEvents.DisableUnneededObjects -= DisableVisualAndMechanics; }

    void EmitHitParticle()
    {
        if (emittedHitParticle) return;
        if (hitParticle) hitParticle.Emit(facingDirection);
        emittedHitParticle = true;
    }

    protected override void PhysicsProcess(float dt)
    {
        base.PhysicsProcess(dt);
        timerSinceSpawn += dt;
        if (!HasHealth) { DisableVisualAndMechanics(); EmitHitParticle(); }

        if (countdownToDestruction > 0f)
        {
            countdownToDestruction += dt;
            if (countdownToDestruction > timeOutsideScreen) DestroyActor();
        }
        else if (timerSinceSpawn > 2f && Renderer && !Renderer.isVisible) DestroyActor();
    }

    /// <summary>hit(body): chamado pelo DamageOnTouch/trigger.</summary>
    public virtual void HitTarget(GameObject target)
    {
        if (hitSound && audioSource) { audioSource.clip = hitSound; audioSource.Play(); }
        var a = target.GetComponentInParent<X8Actor>();
        if (a) a.Damage(damage, this);
        else target.GetComponentInParent<IDamageable>()?.TakeDamage(damage, transform.position);
        EmitHitParticle();
        DisableVisualAndMechanics();
        Hit?.Invoke();
    }

    public virtual void Deflect(GameObject body) => DisableVisualAndMechanics();

    public void DisableVisualAndMechanics()
    {
        DisableProjectileVisual();
        DisableParticleVisual();
        DisableDamage();
        countdownToDestruction = 0.01f;
    }

    public virtual void Leave(GameObject body) { }

    /// <summary>projectile_setup: direção, ponto de saída (px Godot relativo à arma, x espelhado) e velocidade extra do lançador.</summary>
    public void ProjectileSetup(int direction, Vector2 spawnPointPx, float launcherVelocity = 0f)
    {
        ReferencesSetup(direction);
        PositionSetup(spawnPointPx, direction);
        LaunchSetup(direction, launcherVelocity);
        PlayFireSound();
        ProjectileStarted?.Invoke();
    }

    protected virtual void ReferencesSetup(int direction)
    {
        SetDirection(direction, true);
        if (audioSource) originalPitch = audioSource.pitch;
    }

    void PositionSetup(Vector2 spawnPx, int dir)
    {
        float y = spawnPx.y + UnityEngine.Random.Range(-verticalPositionRange, verticalPositionRange);
        transform.position += (Vector3)X8Actor.PxToUnity(new Vector2(spawnPx.x * dir, y));
        facingDirection = dir;
    }

    protected void PlayFireSound(bool pitch = true)
    {
        if (!fireSound || !audioSource) return;
        if (pitch) audioSource.pitch = originalPitch + UnityEngine.Random.Range(-0.05f, 0f);
        audioSource.clip = fireSound; audioSource.Play();
    }

    protected virtual void LaunchSetup(int direction, float launcherVelocity = 0f) =>
        SetHorizontalSpeed((horizontalVelocity + launcherVelocity) * direction);

    protected void DisableProjectileVisual() { if (Renderer) Renderer.enabled = false; }
    protected void DisableParticleVisual() { if (trailParticles) trailParticles.gameObject.SetActive(false); }
    protected virtual void DisableDamage()
    {
        if (damageOnTouch != null) damageOnTouch.Deactivate();
        else foreach (var c in GetComponentsInChildren<Collider2D>()) if (c.isTrigger) c.enabled = false;
    }

    public override void DestroyActor() { ProjectileEnd?.Invoke(this); base.DestroyActor(); }
    void OnBecameInvisible() { if (countdownToDestruction <= 0f && timerSinceSpawn > 0.1f) countdownToDestruction = 0.01f; }
    public bool CanBeHit() => Renderer == null || Renderer.enabled;
}

/// <summary>Porte de actual_center.gd: repassa dano para outro ator (ex.: um corpo grande com centro real).</summary>
public class X8ActualCenter : MonoBehaviour, IDamageable
{
    public X8Actor damageTarget;
    public void TakeDamage(float amount, Vector2 sourcePosition)
    {
        if (damageTarget) damageTarget.Damage(amount, this);
        else Debug.LogError("X8ActualCenter: sem alvo de dano", this);
    }
}
