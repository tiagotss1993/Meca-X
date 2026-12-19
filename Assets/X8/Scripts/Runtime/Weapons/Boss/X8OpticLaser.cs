using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Porte de OpticShield.gd (o LASER disparado pelo escudo): feixe longo (901x24 px) que dura 0,1 s de dano e some em 1,25 s.
/// Prefab: SpriteRenderer(+Animator) + BoxCollider2D trigger (901x24, offset x 469,5 px) + este script. O escudo o gira na direção do alvo.
/// </summary>
public class X8OpticLaser : X8PlayerProjectile
{
    public Animator shockwave;                         // opcional (animação "shockwave")
    protected override void OnSetup() { if (shockwave) shockwave.PlayDefault(0f); }
    protected override void OnUpdate(float dt)
    {
        if (timer > 0.1f) DisableDamage();
        if (timer > 1.25f) DestroyProjectile();
    }
    protected override void OnHit(float hp) { DisableDamage(); timer = 0f; }
    protected override void OnDeflect() { }
}
