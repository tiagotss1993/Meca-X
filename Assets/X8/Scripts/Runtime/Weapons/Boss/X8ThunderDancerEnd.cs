using System.Collections;
using UnityEngine;

/// <summary>Porte de ThunderDancerEnd.gd: rastro/clarão do dash carregado (visual + dano ligados desde o início).</summary>
public class X8ThunderDancerEnd : X8PlayerProjectile
{
    protected override void OnSetup() { EnableVisuals(); EnableDamage(); if (anim) anim.PlayDefault(0f); }
    protected override void OnHit(float hp) { }
    protected override void OnDeflect() { if (anim) anim.speed = 2f; }
}
