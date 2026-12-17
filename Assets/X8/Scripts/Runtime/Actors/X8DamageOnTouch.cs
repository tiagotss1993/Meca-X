using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Porte de DamageOnTouch.gd (Node2D + Area2D filha): causa dano contínuo a quem encosta na área.
/// COMO USAR: no GameObject que tem o Collider2D "Is Trigger" (a área de dano, geralmente um filho do inimigo)
/// adicione este script. O "dono" (quem aparece como inflicter e cuja morte desliga o dano) é o X8Actor pai.
/// damageMask = camadas que levam dano (o Godot usa o grupo "Player").
/// Quem usa IX8Deactivatable (X8GenericProjectile, X8WeaponShot) pode desligar este dano.
/// </summary>
public class X8DamageOnTouch : MonoBehaviour, IX8Deactivatable
{
    public bool active = true;
    public bool debugLogs;
    public float damage = 1f;
    public LayerMask damageMask;
    public bool disableOnDeath = true;
    public float damageFrequency = 0.016f;

    public event System.Action TouchTarget;

    readonly List<Collider2D> targets = new List<Collider2D>();
    float timer, nextDamageTime = 0.02f;
    bool canHit = true;
    X8Actor owner;

    void Awake() { owner = GetComponentInParent<X8Actor>(); }
    void OnEnable() { if (owner && disableOnDeath) owner.ZeroHealth += OnDeath; }
    void OnDisable() { if (owner) owner.ZeroHealth -= OnDeath; }

    public void Activate() { if (!active) { active = true; timer = 0f; } }
    public void Deactivate() { active = false; }
    void OnDeath() { canHit = false; Deactivate(); }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (((1 << other.gameObject.layer) & damageMask.value) == 0) return;
        if (targets.Contains(other)) return;
        targets.Add(other);
        nextDamageTime = 0f; timer = 0f;                    // _Setup
        if (debugLogs) Debug.Log($"{name}: hit {other.name}", this);
    }
    void OnTriggerExit2D(Collider2D other) { targets.Remove(other); }

    void FixedUpdate()
    {
        if (!active || GamePause.IsPaused) return;
        timer += Time.fixedDeltaTime;
        bool should = timer > 0.02f ? (timer > nextDamageTime && targets.Count > 0) : targets.Count > 0;
        if (should && canHit) DealToTargets();
    }

    void DealToTargets()
    {
        for (int i = targets.Count - 1; i >= 0; i--)
        {
            var t = targets[i];
            if (!t) { targets.RemoveAt(i); continue; }
            Vector2 src = owner ? (Vector2)owner.transform.position : (Vector2)transform.position;
            var a = t.GetComponentInParent<X8Actor>();
            if (a) a.Damage(damage, owner);
            else t.GetComponentInParent<IDamageable>()?.TakeDamage(damage, src);
            TouchTarget?.Invoke();
        }
        nextDamageTime = timer + damageFrequency;
    }

    /// <summary>handle_direction: espelha a área conforme a direção do ator.</summary>
    public void HandleDirection()
    {
        if (owner) { var s = transform.localScale; s.x = Mathf.Abs(s.x) * (owner.GetDirection() < 0 ? -1 : 1); transform.localScale = s; }
    }
}
