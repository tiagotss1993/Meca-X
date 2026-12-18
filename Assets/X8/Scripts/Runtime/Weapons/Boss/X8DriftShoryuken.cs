using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Porte de DriftShoryuken.gd: o "golpe" do tiro carregado. Segue o jogador a cada frame, dá dano uma vez por alvo
/// (não some ao acertar) e some em Finish() (chamado pela arma). Destrói-se 2,5 s depois de terminar.
/// </summary>
public class X8DriftShoryuken : X8PlayerProjectile
{
    public ParticleSystem trail, remains, dashParticle;
    public float destroyDelay = 2.5f;
    readonly HashSet<Collider2D> hitTargets = new HashSet<Collider2D>();
    bool finished;

    protected override void OnSetup()
    {
        // position_things: collider e partícula são desenhados olhando p/ a direita. Se o sprite está num filho,
        // espelha na mão; se o SpriteRenderer está na raiz, o localScale.x negativo do Launch já espelha tudo.
        var visualTr = sprite ? sprite : (rend ? rend.transform : transform);
        bool rootFlipped = visualTr == transform;
        if (!rootFlipped)
        {
            foreach (var c in GetComponents<Collider2D>()) c.offset = new Vector2(c.offset.x * direction, c.offset.y);
            if (dashParticle) { var p = dashParticle.transform.localPosition; p.x *= direction; dashParticle.transform.localPosition = p; }
        }
        if (dashParticle) StartCoroutine(PlayDash());
        if (trail) trail.Play();
    }

    IEnumerator PlayDash() { yield return new WaitForSeconds(0.1f); if (dashParticle) dashParticle.Play(); }

    protected override void OnUpdate(float dt)
    {
        velocityPx = Vector2.zero;
        if (finished) return;
        var pl = X8GameManager.Player;
        if (pl) transform.position = pl.transform.position;
    }

    protected override void HitTarget(Collider2D other)
    {
        if (!hitTargets.Add(other)) return;
        DamageTarget(other);                    // _OnHit não faz nada: continua ativo
    }

    protected override void OnDeflect() { }
    protected override void OnScreenExit() { }
    public override void Deflect(GameObject by) { }

    public void Finish()
    {
        if (finished) return;
        finished = true;
        DisableDamage();
        if (trail) trail.Stop();
        if (remains) remains.Play();
        if (rend) rend.enabled = false;
        ending = true;
        Destroy(gameObject, destroyDelay);
    }

    void OnEnable() { PlayerEvents.PlayerDeath += Finish; }
    void OnDisable() { PlayerEvents.PlayerDeath -= Finish; }
}
