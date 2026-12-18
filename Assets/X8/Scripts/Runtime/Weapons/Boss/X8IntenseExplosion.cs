using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Porte de IntenseExplosion.gd: explosão com dano contínuo (a cada 0,064 s). Animator: "intro" → "loop" (0,45 s) → "loop_end".
/// Dura ~1 s. Luz e som opcionais.
/// </summary>
public class X8IntenseExplosion : X8PlayerProjectile
{
    public float interval = 0.064f;
    public string introState = "intro", loopState = "loop", endState = "loop_end";
    public float introDuration = 0.3f;                       // duração do clip "intro" (Godot: animation.has_finished_last)
    public AudioSource sound;
    readonly List<Collider2D> targets = new List<Collider2D>();
    float damageTimer;
    bool endingAnim;

    protected override void OnSetup()
    {
        if (anim) anim.Play(introState, 0, 0f);
        if (rend) rend.enabled = true;
        if (sound) { sound.pitch = Random.Range(0.725f, 0.775f); sound.Play(); }
    }

    protected override void OnPopIn() { }

    protected override void OnUpdate(float dt)
    {
        if (!endingAnim)
        {
            damageTimer += dt;
            if (damageTimer > interval) { DamageList(); damageTimer = 0f; }
        }
        if (attackStage == 0 && timer > introDuration) { if (anim) anim.Play(loopState); NextAttackStage(); }
        else if (attackStage == 1 && timer > 0.45f)
        {
            if (anim) anim.Play(endState);
            DisableDamage(); endingAnim = true; NextAttackStage();
        }
        else if (attackStage == 2 && timer > 1f) DestroyProjectile();
    }

    void DamageList()
    {
        targets.RemoveAll(t => !t);
        foreach (var t in targets)
        {
            var a = t.GetComponentInParent<X8Actor>();
            if (a) a.Damage(damage, this); else t.GetComponentInParent<IDamageable>()?.TakeDamage(damage, transform.position);
        }
    }

    protected override void HitTarget(Collider2D other) { if (!targets.Contains(other)) targets.Add(other); }
    protected override void LeaveTarget(Collider2D other) { targets.Remove(other); }
    protected override void OnHit(float hp) { }
    protected override void OnDeflect() { }
    protected override void OnScreenExit() { }
}
