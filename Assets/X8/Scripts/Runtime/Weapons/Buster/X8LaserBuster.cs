using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Porte de Laser Buster.gd (carga nível 4 do conjunto Icarus): feixe fixo de 1,8 s com dano contínuo
/// (a cada 0,3 s) em tudo que está dentro. Nasce 30 px à frente. Não pode ser defletido nem some ao acertar.
/// Animator: estado "end" no fim. 'beamAnimator' opcional (segundo sprite do feixe).
/// </summary>
public class X8LaserBuster : X8PlayerProjectile
{
    public float duration = 1.8f, damageFrequency = 0.3f, forwardOffsetPx = 30f;
    public float damageToWeakness = 10f;
    public Animator beamAnimator;
    public AudioClip fireSound;
    public AudioSource audioSource;
    readonly List<Collider2D> targets = new List<Collider2D>();
    float nextDamage = 0.02f;

    protected override void OnSetup()
    {
        transform.position += Vector3.right * (forwardOffsetPx / ppu * direction);
        if (rend) rend.enabled = true;
        if (anim) anim.PlayDefault(0f);
        if (beamAnimator) beamAnimator.PlayDefault(0f);
        if (audioSource && fireSound) audioSource.PlayOneShot(fireSound);
        velocityPx = Vector2.zero;
    }

    protected override void OnPopIn() { }
    protected override void HitTarget(Collider2D other) { if (!targets.Contains(other)) targets.Add(other); }
    protected override void LeaveTarget(Collider2D other) { targets.Remove(other); }
    protected override void OnDeflect() { }
    protected override void OnScreenExit() { }

    protected override void OnUpdate(float dt)
    {
        if (!ending && timer > nextDamage)
        {
            for (int i = targets.Count - 1; i >= 0; i--)
            {
                if (!targets[i]) { targets.RemoveAt(i); continue; }
                base.DamageTarget(targets[i]);
            }
            nextDamage = timer + damageFrequency;
        }
        if (timer > duration && !ending)
        {
            if (anim) anim.Play("end", 0, 0f);
            if (beamAnimator) beamAnimator.Play("end", 0, 0f);
            targets.Clear();
            ending = true;
            DisableDamage();
        }
        if (timer > duration + 0.5f) DestroyProjectile();
    }
}
