using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Porte de DriftDiamondProjectile.gd: espinho de gelo. Ao bater no cenário: se o cenário se move, quebra;
/// senão gruda na parede (alpha 0.2, sem dano) e quebra depois de 1 s.
/// </summary>
public class X8DriftDiamond : X8MultiShotProjectile
{
    public ParticleSystem trail, remains;
    bool wallStuck;
    float stuckTimer;

    protected override void OnPopIn() { if (trail) trail.Play(); }

    protected override void OnUpdate(float dt)
    {
        if (!wallStuck) return;
        velocityPx = Vector2.zero;
        stuckTimer += dt;
        if (stuckTimer > 1f && !ending) Shatter();
    }

    protected override void OnHitScenery(Collider2D ground)
    {
        if (wallStuck || ending) return;
        if (rend) rend.enabled = true;
        var body = ground.attachedRigidbody;
        bool moving = body && body.bodyType != RigidbodyType2D.Static && Speed(body) > 0.01f;
        if (moving) { if (remains) remains.Play(); DisableVisuals(); return; }
        wallStuck = true;
        DisableDamage();
        Stop();
        if (trail) trail.Stop();
        SetAlpha(0.2f);
        if (timer < 0.05f) Shatter();
    }

    static float Speed(Rigidbody2D b)
    {
#if UNITY_6000_0_OR_NEWER
        return b.linearVelocity.magnitude;
#else
        return b.velocity.magnitude;
#endif
    }

    void SetAlpha(float a) { if (rend) { var c = rend.color; c.a = a; rend.color = c; } }

    void Shatter()
    {
        SetAlpha(0.5f);
        if (remains) remains.Play();
        DisableVisuals();
        ending = true;
    }

    protected override void DisableVisuals() { if (trail) trail.Stop(); base.DisableVisuals(); }
    protected override void OnHit(float hp) { if (remains) remains.Play(); base.OnHit(hp); }
    protected override void OnDeflect() { if (remains) remains.Play(); base.OnDeflect(); }
}
