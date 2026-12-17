using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Porte de SqueezeBomb.gd: bomba lenta que desacelera até parar e causa dano contínuo (a cada 0,064 s) a quem está dentro.
/// Dura 'duration' s, depois toca a animação "expire". Ignora escudos. gigacrash (evento) encerra.
/// Animator: estado "expire" (nome em endAnimName). Prefab: collider trigger principal (+ opcional 2º collider).
/// </summary>
public class X8SqueezeBomb : X8PlayerProjectile
{
    [Header("Squeeze Bomb")]
    public float duration = 3f;
    public float moveSpeed = 100f;
    public string endAnimName = "expire";
    public bool deflectable = true;
    public float flashDuration = 0.25f;
    public float forwardStart = 16f;        // px
    public float damageInterval = 0.064f;
    public AudioSource pointSound, loopSound;

    readonly List<Collider2D> targetList = new List<Collider2D>();
    float damageTimer;
    bool expiring;

    protected override void OnSetup()
    {
        X8GameEvents.Gigacrash += End_;
        if (pointSound) pointSound.Play();
        if (loopSound) loopSound.Play();
        transform.position += Vector3.right * (forwardStart / ppu * direction);
        if (rend) { rend.enabled = true; StartCoroutine(Flash()); }
        StartCoroutine(Decelerate());
        // collider principal deslocado para o lado da direção
        var col = GetComponent<Collider2D>();
        if (col) col.offset = new Vector2(Mathf.Abs(col.offset.x) * direction, col.offset.y);
    }

    protected override void OnDestroy() { X8GameEvents.Gigacrash -= End_; base.OnDestroy(); }

    IEnumerator Flash()
    {
        for (float t = 0; t < flashDuration; t += Time.deltaTime)
        {
            float k = Mathf.Lerp(10f, 1f, t / flashDuration);
            rend.color = new Color(k, k, k, 1f); yield return null;
        }
        rend.color = Color.white;
    }

    IEnumerator Decelerate()
    {
        float total = Mathf.Max(0.01f, duration - 0.5f);
        for (float t = 0; t < total && !expiring; t += Time.fixedDeltaTime)
        {
            velocityPx.x = Mathf.Lerp(moveSpeed * direction, 0f, t / total);
            yield return new WaitForFixedUpdate();
        }
        velocityPx.x = 0f;
    }

    protected override void OnUpdate(float dt)
    {
        if (!expiring)
        {
            damageTimer += dt;
            if (damageTimer > damageInterval) { DamageTargetsInList(); damageTimer = 0f; }
        }
        if (attackStage == 0 && timer > duration) End();
        else if (attackStage == 1 && timer > 1f) DestroyProjectile();
    }

    void End_() => End();
    public void End()
    {
        if (expiring) return;
        expiring = true;
        if (anim) anim.Play(endAnimName);
        DisableDamage();
        NextAttackStage();
    }

    void DamageTargetsInList()
    {
        targetList.RemoveAll(t => !t);
        foreach (var t in targetList)
        {
            var a = t.GetComponentInParent<X8Actor>();
            if (a) a.Damage(damage, this); else t.GetComponentInParent<IDamageable>()?.TakeDamage(damage, transform.position);
        }
    }

    // o hit só registra o alvo (dano contínuo), não destrói
    protected override void HitTarget(Collider2D other) { if (!targetList.Contains(other)) targetList.Add(other); }
    protected override void LeaveTarget(Collider2D other) { targetList.Remove(other); }
    protected override void OnHit(float hp) { }

    public override void Deflect(GameObject by) { }                 // Godot: deflect() vazio na bomba em si
    /// <summary>Chamado pelo X8Deflectable do filho (escudo inimigo acertou a bomba).</summary>
    public void DeflectedByShield()
    {
        if (!deflectable) return;
        DisableDamage(); StopAllCoroutines(); Stop(); expiring = true;
        if (anim) anim.Play(endAnimName);
        Destroy(gameObject, 3f);
    }

    protected override void OnScreenExit() { }                      // a bomba não some por sair da tela
}


