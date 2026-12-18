using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Porte de GigaCrashExplosion.gd: a explosão do tamanho da tela (398x224 px) que segue o centro da câmera.
/// Dano contínuo a cada 0,064 s em todos os alvos dentro; dura 'duration' (2 s); depois some em fade.
/// Prefab: SpriteRenderer(+Animator) + BoxCollider2D trigger 398x224 + ParticleSystems (smoke, explosionParticles) +
/// SpriteRenderers 'black' e 'red' (fundo, fade) + AudioSource 'sound'.
/// </summary>
public class X8GigaCrashExplosion : X8PlayerProjectile
{
    public const bool ContinuousDamage = true;
    public ParticleSystem smoke, explosionParticles;
    public SpriteRenderer black, red;
    public AudioSource sound;
    public float duration = 2f, interval = 0.064f;
    readonly List<Collider2D> targets = new List<Collider2D>();
    float damageTimer;

    protected override void OnSetup()
    {
        if (rend) rend.enabled = true;
        if (sound) sound.Play();
        X8GameEvents.EmitGigacrash();
        FollowCamera();
    }

    protected override void OnPopIn() { }
    protected override void HitTarget(Collider2D other) { if (!targets.Contains(other)) targets.Add(other); }
    protected override void LeaveTarget(Collider2D other) { targets.Remove(other); }
    protected override void OnDeflect() { }
    protected override void OnHit(float hp) { }
    protected override void OnScreenExit() { }

    void FollowCamera()
    {
        var cam = X8GameManager.MainCamera ? X8GameManager.MainCamera : Camera.main;
        if (cam) transform.position = new Vector3(cam.transform.position.x, cam.transform.position.y, transform.position.z);
    }

    protected override void OnUpdate(float dt)
    {
        FollowCamera();
        damageTimer += dt;
        if (damageTimer > interval)
        {
            damageTimer = 0f;
            for (int i = targets.Count - 1; i >= 0; i--)
            {
                if (!targets[i]) { targets.RemoveAt(i); continue; }
                base.DamageTarget(targets[i]);
            }
        }
        if (attackStage == 0 && timer > duration)
        {
            if (explosionParticles) explosionParticles.Stop();
            if (smoke) smoke.Stop();
            DisableDamage();
            StartCoroutine(Fade());
            NextAttackStage();
        }
        else if (attackStage == 1 && timer > 0.5f) DestroyProjectile();
    }

    IEnumerator Fade()
    {
        yield return new WaitForSeconds(0.15f);
        for (float t = 0; t < 0.25f; t += Time.deltaTime)
        {
            float a = 1f - t / 0.25f;
            if (black) { var c = black.color; c.a = a; black.color = c; }
            if (red) { var c = red.color; c.a = a; red.color = c; }
            yield return null;
        }
        if (black) { var c = black.color; c.a = 0; black.color = c; }
        if (red) { var c = red.color; c.a = 0; red.color = c; }
    }
}
