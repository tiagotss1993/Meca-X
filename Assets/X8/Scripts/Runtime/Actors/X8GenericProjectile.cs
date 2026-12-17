using System;
using UnityEngine;

/// <summary>
/// Porte de GenericProjectile.gd (projéteis de inimigos/chefes). Velocidade em px/s com y PARA BAIXO (como o Godot).
/// Subclasses sobrescrevem OnSetup / OnUpdate / OnHit / OnDeflect / OnScreenExit.
/// Quem causa o dano (DamageOnTouch, a ser portado) chama Hit(alvo) / Deflect(deflector).
/// Precisa de Rigidbody2D (Dynamic, Gravity Scale 0).
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class X8GenericProjectile : MonoBehaviour
{
    public enum Team { Enemy, Player }

    public bool active;
    public bool debugLogs;
    public Team team = Team.Enemy;
    public float damage = 1f, damageToBosses = 1f, damageToWeakness = 1f;
    public float timeOffScreen = 0.05f;
    public Transform sprite;                       // "animatedSprite"

    [HideInInspector] public int facingDirection = 1;
    [HideInInspector] public Vector2 velocity;     // px/s, y para baixo
    [HideInInspector] public float timer;
    [HideInInspector] public int attackStage;
    [HideInInspector] public GameObject creator;

    public event Action<GameObject> HitEvent, DeflectEvent;
    public event Action<X8GenericProjectile> ProjectileEnd;
    public event Action ZeroHealth;

    protected Rigidbody2D body;
    protected SpriteRenderer rend;
    IX8Deactivatable damageOnTouch;
    float offScreenTimer;
    bool wasVisible;
    string lastMessage;

    protected virtual void Awake()
    {
        body = GetComponent<Rigidbody2D>(); body.gravityScale = 0f; body.freezeRotation = true;
        if (!sprite) { var r = GetComponentInChildren<SpriteRenderer>(); if (r) sprite = r.transform; }
        if (sprite) rend = sprite.GetComponent<SpriteRenderer>();
        damageOnTouch = GetComponentInChildren<IX8Deactivatable>();
    }

    protected virtual void OnEnable() { X8GameEvents.DisableUnneededObjects += Destroy_; }
    protected virtual void OnDisable() { X8GameEvents.DisableUnneededObjects -= Destroy_; }

    /// <summary>Chamado por quem instancia (initialize).</summary>
    public void Initialize(int direction)
    {
        Log("Initializing");
        Activate(); ResetTimer(); SetDirection(direction); OnSetup();
    }
    public void SetCreator(GameObject c) { creator = c; Log("Setting creator: " + c.name); }

    public void Activate() { active = true; }
    public void Deactivate() { active = false; }
    public void ResetTimer() => timer = 0f;
    public void NextAttackStage() { attackStage++; ResetTimer(); }
    public void PreviousAttackStage() { attackStage--; ResetTimer(); }
    public void GoToAttackStage(int s) { attackStage = s; ResetTimer(); }

    public void SetDirection(int dir)
    {
        facingDirection = dir;
        if (sprite) { var s = sprite.localScale; s.x = Mathf.Abs(s.x) * dir; sprite.localScale = s; }
    }
    public int GetDirection() => facingDirection;
    public int GetFacingDirection() => facingDirection;

    public void Deflect(GameObject deflector) { OnDeflect(); DeflectEvent?.Invoke(deflector); }

    public void Hit(GameObject target)
    {
        if (!active) return;
        Log("Hit " + target.name);
        OnHit(DamageTarget(target));
    }

    protected virtual void OnSetup() { }
    /// <summary>_DamageTarget: devolve a vida restante do alvo.</summary>
    protected virtual float DamageTarget(GameObject target)
    {
        var a = target.GetComponentInParent<X8Actor>();
        if (a) return a.Damage(damage, this);
        var d = target.GetComponentInParent<IDamageable>();
        if (d != null) { d.TakeDamage(damage, transform.position); return 0f; }
        return 0f;
    }
    protected virtual void OnHit(float targetRemainingHp) { DisableVisuals(); HitEvent?.Invoke(null); }
    protected virtual void OnDeflect() { Log("Deflected"); DisableVisuals(); }
    protected virtual void OnUpdate(float dt) { }
    protected virtual void OnScreenExit() { Log("Exited Screen"); Destroy_(); }

    protected virtual void FixedUpdate()
    {
        if (GamePause.IsPaused) { body.linearVelocity = Vector2.zero; return; }
        if (!active) return;
        timer += Time.fixedDeltaTime;
        HandleOffScreen(Time.fixedDeltaTime);
        OnUpdate(Time.fixedDeltaTime);
        body.linearVelocity = X8Actor.PxToUnity(velocity);        // process_movement
    }

    void HandleOffScreen(float dt)
    {
        bool vis = rend ? rend.isVisible : true;
        if (wasVisible && !vis) OnScreenExit();                    // screen_exited
        if (vis) wasVisible = true;
        if (offScreenTimer > timeOffScreen) { Log("Off screen for too long"); Destroy_(); }
        else if (!vis && wasVisible) offScreenTimer += dt;
        else offScreenTimer = 0f;
    }

    protected void DisableVisuals() { Log("Disabling Visuals"); if (rend) rend.enabled = false; Destroy_(); }
    protected void EnableVisuals() { if (rend) rend.enabled = true; }
    protected void DisableDamage() => damageOnTouch?.Deactivate();
    public virtual void Leave(GameObject body_) { }

    public void Destroy_()
    {
        if (!this) return;
        Log("Being Destroyed");
        ProjectileEnd?.Invoke(this);
        Destroy(gameObject);
    }

    // velocidade (API do Godot)
    public void SetHorizontalSpeed(float s) => velocity.x = s;
    public void AddHorizontalSpeed(float s) => velocity.x += s;
    public float GetHorizontalSpeed() => velocity.x;
    public float GetVerticalSpeed() => velocity.y;
    public void AddVerticalSpeed(float s) => velocity.y += s;
    public void SetVerticalSpeed(float s) => velocity.y = s;
    protected void ProcessGravity(float dt, float gravity = 900f, float maxFall = 400f)
    {
        AddVerticalSpeed(gravity * dt); if (GetVerticalSpeed() > maxFall) SetVerticalSpeed(maxFall);
    }

    protected void Log(string msg)
    {
        if (!debugLogs || msg == lastMessage) return;
        Debug.Log((creator ? creator.name + "." : "") + name + ": " + msg, this); lastMessage = msg;
    }
}
