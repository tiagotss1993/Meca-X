using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Porte de GigaCrashStart.gd (CrashIllusion.tscn): a "ilusão" do Giga Crash. Pausa o jogo 0,75 s (intro), então cria a
/// explosão no centro da câmera + tremor, e roda fire_loop (1 s) -> fire_idle (0,25 s) -> fire_end -> termina (evento Ended).
/// Animator com estados: intro, fire_loop, fire_idle, fire_end. 'flash' opcional gira 90 graus aos 0,4 s/0,5 s.
/// Prefab: SpriteRenderer+Animator + Collider2D trigger pequeno (exigido por Projectile) + este script.
/// </summary>
public class X8GigaCrashStart : X8PlayerProjectile
{
    public X8GigaCrashExplosion crash;
    public Animator animator;
    public Transform flash;
    public Animator flashAnimator;
    public float fireEndDuration = 0.3f;                    // duração do clip "fire_end" (Godot: animation.has_finished_last)
    public event Action Ended;
    PlayerController2D player;
    bool paused, ended;

    public void Run(PlayerController2D p)
    {
        player = p;
        transform.position = p.transform.position;
        if (rend) rend.enabled = true;
        StartCoroutine(Sequence());
    }

    public override void Launch(int dir, float pixelsPerUnit) { direction = dir; ppu = pixelsPerUnit; }
    protected override void FixedUpdate() { }                   // sem movimento/dano próprio
    protected override void OnTriggerEnter2D(Collider2D other) { }

    void Update() { if (player && !ended) transform.position = player.transform.position; }

    void Play(string s) { if (animator) animator.Play(s, 0, 0f); }

    IEnumerator Sequence()
    {
        GamePause.Pause("GigaCrash"); paused = true;
        Play("intro");
        StartCoroutine(FlashRotate());
        yield return new WaitForSeconds(0.75f);
        Unpause();
        if (crash)
        {
            var c = Instantiate(crash);
            c.Launch(1, ppu > 0 ? ppu : 16f);
        }
        X8GameEvents.EmitScreenshake(0.85f);
        Play("fire_loop");
        StartCoroutine(Shake(0.35f)); StartCoroutine(Shake(0.65f));
        yield return new WaitForSeconds(1.0f);
        Play("fire_idle");
        yield return new WaitForSeconds(0.25f);
        Play("fire_end");
        yield return new WaitForSeconds(fireEndDuration);
        End();
    }

    IEnumerator Shake(float delay) { yield return new WaitForSeconds(delay); X8GameEvents.EmitScreenshake(0.25f); }

    IEnumerator FlashRotate()
    {
        yield return new WaitForSeconds(0.4f);
        if (flashAnimator) flashAnimator.PlayDefault(0f);
        yield return new WaitForSeconds(0.1f);
        if (flash) flash.Rotate(0, 0, 90f);
        if (flashAnimator) flashAnimator.PlayDefault(0f);
    }

    void Unpause() { if (paused) { GamePause.Unpause("GigaCrash"); paused = false; } }

    void End()
    {
        if (ended) return;
        ended = true;
        Unpause();
        if (rend) rend.enabled = false;
        Ended?.Invoke();
        Destroy(gameObject, 1f);
    }

    /// <summary>on_death: o jogador morreu no meio.</summary>
    public void OnDeath() { Unpause(); StopAllCoroutines(); if (rend) rend.enabled = false; End(); }

    void OnDestroy() { Unpause(); }
}
