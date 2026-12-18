using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Porte de ChargedDriftDiamond.gd (não usado pelo Player.tscn, mantido por fidelidade): diamante giratório a 400 px/s.
/// O Godot causa o dano DUAS vezes (_DamageTarget chama damage 2x) — reproduzido em 'doubleDamage'.
/// Extra: quebra ao bater no cenário (no original ele ficaria girando parado na parede).
/// </summary>
public class X8DriftDiamondCharged : X8PlayerProjectile
{
    public ParticleSystem trail, remains;
    public AudioSource crash;
    public bool doubleDamage = true;
    public bool shatterOnScenery = true;

    protected override void OnSetup() { velocityPx = new Vector2(400f * direction, 0f); }

    protected override void OnPopIn() { if (trail) trail.Play(); }

    protected override void OnUpdate(float dt)
    {
        if (!ending && rend) rend.transform.Rotate(0f, 0f, -12f * direction * Mathf.Rad2Deg * dt);
    }

    protected override float DamageTarget(Collider2D other)
    {
        float hp = base.DamageTarget(other);
        return doubleDamage ? base.DamageTarget(other) : hp;
    }

    protected override void OnHitScenery(Collider2D ground) { if (shatterOnScenery && !ending) Shatter(); }
    protected override void OnHit(float hp) { Shatter(); }
    protected override void OnDeflect() { Shatter(); }

    void Shatter()
    {
        if (ending) return;
        if (rend) rend.enabled = true;
        if (remains) remains.Play();
        if (trail) trail.Stop();
        DisableVisuals();
        if (crash) { crash.pitch = Random.Range(0.9f, 1.1f); crash.Play(); }
    }
}
