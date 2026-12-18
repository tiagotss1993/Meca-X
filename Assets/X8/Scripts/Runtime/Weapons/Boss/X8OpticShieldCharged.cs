using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Porte de OpticShieldCharged.gd: raio vertical (90x423 px) com dano contínuo a cada 0,064 s nos alvos dentro dele.
/// Animação "loop" a partir de 0,12 s; "end" aos 1,45 s; some 0,5 s depois. Ignora escudos e destrói coisas (const).
/// </summary>
public class X8OpticShieldCharged : X8PlayerProjectile
{
    public const bool ContinuousDamage = true, BypassShield = true, Destroyer = true;
    public Animator animator, animator2;
    public AudioSource thunder;
    public float interval = 0.064f;
    readonly List<Collider2D> targets = new List<Collider2D>();
    float damageTimer;

    protected override void OnSetup()
    {
        Play("start");
        if (thunder) { thunder.pitch = Random.Range(0.93f, 1.07f); thunder.Play(); }
        StartCoroutine(Sequence());
        attackStage = 1; timer = 0f;
    }

    IEnumerator Sequence()
    {
        yield return new WaitForSeconds(0.12f);
        Play("loop");
        yield return new WaitForSeconds(1.45f - 0.12f);
        Play("end");
        NextAttackStage();                                // estágio 2
    }

    void Play(string s) { if (animator) animator.Play(s, 0, 0f); if (animator2) animator2.Play(s, 0, 0f); }

    protected override void HitTarget(Collider2D other) { if (!targets.Contains(other)) targets.Add(other); }
    protected override void LeaveTarget(Collider2D other) { targets.Remove(other); }
    protected override void OnDeflect() { }

    protected override void OnUpdate(float dt)
    {
        if (attackStage == 1)
        {
            damageTimer += dt;
            if (damageTimer > interval)
            {
                damageTimer = 0f;
                for (int i = targets.Count - 1; i >= 0; i--)
                {
                    if (!targets[i]) { targets.RemoveAt(i); continue; }
                    base.DamageTarget(targets[i]);
                }
                X8GameEvents.EmitScreenshake(0.2f);
            }
        }
        else if (attackStage == 2)
        {
            DisableDamage();
            if (timer > 0.5f) { DisableVisuals(); attackStage = 3; }
        }
    }
}
