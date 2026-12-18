using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Porte de Shield.gd: o escudo ótico. Segue o jogador (10 s). Ao tocar um projétil inimigo: pisca, dispara o laser
/// (X8OpticLaser) girado até o autor do projétil, destrói/rebate o projétil e some 0,4 s depois. Expira ao tomar dano.
/// Prefab: raiz + Rigidbody2D cinemático + CircleCollider2D trigger raio 40 px + 'front' e 'back' SpriteRenderers (+Animator no back: estado "expand").
/// </summary>
public class X8OpticShieldBubble : X8PlayerProjectile
{
    public X8OpticLaser laser;
    public float duration = 10f;
    public SpriteRenderer front, back;
    public Animator backAnimator;
    public AudioSource shotSound;
    public LayerMask reactMask = ~0;

    PlayerController2D player;
    bool firedLaser;
    float life, healthAtStart;

    public void Init(PlayerController2D p, float ppu)
    {
        player = p; active = true; if (rend) rend.enabled = true;
        healthAtStart = p.CurrentHealth;
        transform.position = p.transform.position;
        StartCoroutine(Tint(2f, 1f, 0.25f));
    }

    void OnEnable() { PlayerEvents.PlayerDeath += Kill; }
    void OnDisable() { PlayerEvents.PlayerDeath -= Kill; }
    void Kill() { Destroy(gameObject); }
    protected override void Awake() { base.Awake(); active = false; }

    // O escudo não usa o movimento do Projectile: segue o jogador.
    public override void Launch(int dir, float pixelsPerUnit) { }

    protected override void FixedUpdate()
    {
        if (!player) return;
        transform.position = player.transform.position;
        if (player.CurrentHealth < healthAtStart) { Expire(); healthAtStart = player.CurrentHealth; }
        life += Time.fixedDeltaTime;
        if (life > duration) Expire();
    }

    /// <summary>expire(): some com fade de 0,25 s e destrói 0,35 s depois.</summary>
    public void Expire()
    {
        if (!active) return;
        active = false;
        StartCoroutine(FadeOut());
        Destroy(gameObject, 0.35f);
    }

    IEnumerator Tint(float from, float to, float dur)
    {
        for (float t = 0; t < dur; t += Time.deltaTime)
        {
            float k = 1f - Mathf.Pow(1f - t / dur, 3f);
            float v = Mathf.Lerp(from, to, k);
            SetColor(new Color(Mathf.Min(v, 1f), Mathf.Min(v, 1f), Mathf.Min(v, 1f), 1f));
            yield return null;
        }
        SetColor(Color.white);
    }

    IEnumerator FadeOut()
    {
        for (float t = 0; t < 0.25f; t += Time.deltaTime)
        {
            float k = t / 0.25f;
            SetColor(new Color(1f - k, 1f, 1f - k, 1f - k));
            yield return null;
        }
        SetColor(new Color(0, 1, 0, 0));
    }

    void SetColor(Color c) { if (front) front.color = c; if (back) back.color = c; }

    protected override void OnTriggerEnter2D(Collider2D other)
    {
        if (!active || ((1 << other.gameObject.layer) & reactMask) == 0) return;
        var proj = other.GetComponentInParent<X8GenericProjectile>();
        if (!proj || proj.team != X8GenericProjectile.Team.Enemy || !proj.active) return;
        React(proj);
    }

    void React(X8GenericProjectile proj)
    {
        if (shotSound) { shotSound.pitch = Random.Range(0.95f, 1.05f); shotSound.Play(); }
        if (backAnimator) backAnimator.Play("expand", 0, 0f);
        if (front) front.enabled = false;
        FireLaser(proj);
        proj.Deflect(gameObject);                      // Godot: deflect() se existir, senão destroy()
        if (proj) { var d = proj.gameObject; if (d) Destroy(d); }
        Destroy(gameObject, 0.4f);                     // destruction_countdown
        active = false;
    }

    void FireLaser(X8GenericProjectile proj)
    {
        if (firedLaser || !laser) return;
        firedLaser = true;
        Vector3 target = proj.creator ? proj.creator.transform.position : proj.transform.position;
        Vector2 d = target - transform.position;
        float ang = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
        var shot = Instantiate(laser, transform.position, Quaternion.Euler(0, 0, ang));
        shot.Launch(1, player ? player.pixelsPerUnit : 16f);
    }
}
