using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Porte de Lemon.gd / Medium Buster.gd / Charged Buster.gd: os tiros do X Buster (derivam de X8PlayerProjectile, então
/// cabem em PlayerController2D.shotPrefabs e X8PlayerArmor.hermesShots/icarusShots).
/// Lemon: some em qualquer acerto. Medium/Charged ('pierceKills'): só somem se o alvo SOBREVIVE (mata e continua).
/// Charged: não pode ser defletido ('deflectable' = false). Sai da tela -> some após 'timeOutsideScreen'.
/// Valores do Godot (px/s, dano): Lemon 360/1; Icarus Lemon 360/4; Medium 360/5; Charged 420/10; Triple 350/15; Aux 175 diag./10.
/// damageToBosses/damageToWeakness ficam guardados para quando os inimigos forem portados (Etapa 4).
/// Prefab: SpriteRenderer(+Animator) + Collider2D trigger + este script (ver X8BusterPrefabBuilder).
/// </summary>
public class X8BusterShot : X8PlayerProjectile
{
    [Header("Buster")]
    public float damageToBosses = 1f, damageToWeakness = 1f;
    public bool pierceKills;
    public bool deflectable = true;
    public bool raiseHitEvents = true;                 // PlayerEvents.HitEnemy / ChargeHitEnemy (recarga de GigaCrash/XDrive, LifeSteal)
    public bool randomizeFirstFrame;                   // Lemon: frame inicial aleatório
    public float timeOutsideScreen = 0.4f;
    public GameObject deflectEffect;                   // prefab opcional (partícula de rebate)
    public ParticleSystem trail;
    public AudioClip fireSound;
    public AudioSource audioSource;

    bool leftScreen;

    protected override void OnSetup()
    {
        velocityPx = new Vector2(speed * direction, 0f);
        if (randomizeFirstFrame && anim) anim.PlayDefault(Random.value);
        if (audioSource && fireSound) { audioSource.pitch = 1f + Random.Range(-0.05f, 0f); audioSource.PlayOneShot(fireSound); }
    }

    protected override void OnPopIn() { if (trail) trail.Play(); }

    protected override void OnUpdate(float dt)
    {
        if (!ending && timer > 2f && rend && !rend.isVisible && !leftScreen) { leftScreen = true; DestroyProjectile(); }
    }

    protected override void OnScreenExit()
    {
        if (leftScreen) return;
        leftScreen = true;
        Destroy(gameObject, timeOutsideScreen);
    }

    protected override void OnHit(float hp)
    {
        bool actor = lastTargetWasActor;
        if (raiseHitEvents && actor)
        {
            if (pierceKills && hp > 0f) PlayerEvents.RaiseChargeHitEnemy();
            if (!(pierceKills && hp <= 0f)) PlayerEvents.RaiseHitEnemy();
        }
        if (pierceKills && hp <= 0f) return;            // matou: o tiro carregado continua
        SpawnHitEffect();
        Shatter();
    }

    bool lastTargetWasActor;
    protected override float DamageTarget(Collider2D other)
    {
        lastTargetWasActor = other.GetComponentInParent<X8Actor>() != null;
        return base.DamageTarget(other);
    }

    protected override void OnHitScenery(Collider2D ground)
    {
        if (ending) return;
        SpawnHitEffect();
        Shatter();
    }

    protected override void OnDeflect()
    {
        if (!deflectable || ending) return;
        if (deflectEffect) Instantiate(deflectEffect, transform.position, Quaternion.identity);
        Shatter();
    }

    void Shatter()
    {
        if (trail) trail.Stop();
        DisableVisuals();                                // ending = true, sem dano
        Destroy(gameObject, Mathf.Max(0.05f, timeOutsideScreen / 3f + 0.1f));
    }

    void SpawnHitEffect()
    {
        if (!hitEffect) return;
        Instantiate(hitEffect, transform.position + new Vector3(direction * hitEffectOffsetPixels / ppu, 0f, 0f), Quaternion.identity);
    }
}
