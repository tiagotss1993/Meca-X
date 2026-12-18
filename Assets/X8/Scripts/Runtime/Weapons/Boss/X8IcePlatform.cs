using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Porte de IcePlatform.gd: plataforma de gelo. "start" -> "idle"; 2 s depois "shatter"; mais 2 s e o collider some
/// (partículas), destruída 2 s depois. Animator opcional com estados start/idle/shatter.
/// </summary>
public class X8IcePlatform : MonoBehaviour
{
    public Animator anim;
    public Collider2D solid;
    public ParticleSystem remains;
    public AudioSource icebreak;
    public float startDuration = 0.3f;     // duração do clip "start" (Godot: animation_finished)
    public SpriteRenderer visual;

    void Start() { StartCoroutine(Life()); }

    IEnumerator Life()
    {
        if (icebreak) icebreak.Play();
        Play("start");
        yield return new WaitForSeconds(startDuration);
        Play("idle");
        yield return new WaitForSeconds(2f);
        Play("shatter");
        if (icebreak) { icebreak.pitch = 1f; icebreak.Play(); }
        yield return new WaitForSeconds(2f);
        if (solid) solid.enabled = false;
        if (icebreak) { icebreak.pitch = 0.85f; icebreak.Play(); }
        if (remains) remains.Play();
        if (visual) visual.enabled = false;
        yield return new WaitForSeconds(2f);
        Destroy(gameObject);
    }

    void Play(string state) { if (anim) anim.Play(state, 0, 0f); }
}
