using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// Porte de CrystalBouncer.gd: cristal que quica nas paredes (ângulo sorteado +-22,5 graus a cada quique)
/// e some após 2 s ou ao parar. É disparado em leque pelo X8MultiShotWeapon (Player.tscn: 3 tiros, speed 420, step 120).
/// O normal do quique vem de Collider2D.Distance contra o cenário tocado.
/// </summary>
public class X8CrystalBouncer : X8MultiShotProjectile
{
    public AudioSource bounceSound;
    public TrailRenderer trail;            // opcional (substitui trail/line2D e rastro do Godot)
    Vector2 lastSpeed;
    Vector3 lastPosition;
    bool hasLast;
    Collider2D selfCol;

    protected override void Awake() { base.Awake(); selfCol = GetComponent<Collider2D>(); }

    protected override void OnUpdate(float dt)
    {
        if (!ending && timer > 2f) { DestroyProjectile(); return; }
        if (hasLast && !ending && (transform.position - lastPosition).sqrMagnitude < 1e-10f) { DestroyProjectile(); return; }
        lastSpeed = velocityPx;
        lastPosition = transform.position; hasLast = true;
    }

    protected override void OnHitScenery(Collider2D ground)
    {
        if (ending) return;
        var d = selfCol.Distance(ground);
        Vector2 n = d.isValid ? d.normal : Vector2.up;
        Vector2 nG = new Vector2(n.x, -n.y);                              // normal no padrão Godot (y para baixo)
        Vector2 v = lastSpeed.sqrMagnitude > 0f ? lastSpeed : velocityPx;
        v = v - 2f * Vector2.Dot(v, nG) * nG;                             // Vector2.bounce
        float a = UnityEngine.Random.Range(-Mathf.PI / 8f, Mathf.PI / 8f);
        float c = Mathf.Cos(a), s = Mathf.Sin(a);
        v = new Vector2(v.x * c - v.y * s, v.x * s + v.y * c);            // rotated
        velocityPx = lastSpeed = v;
        if (bounceSound) { bounceSound.pitch = UnityEngine.Random.Range(0.95f, 1.05f) * 1f; bounceSound.Play(); }
        // update_facing_direction
        direction = v.x > 0f ? 1 : -1;
        var tr = sprite ? sprite : (rend ? rend.transform : transform);
        var sc = tr.localScale; sc.x = Mathf.Abs(sc.x) * direction; tr.localScale = sc;
    }

    protected override void DisableVisuals() { if (trail) trail.emitting = false; base.DisableVisuals(); }
}
