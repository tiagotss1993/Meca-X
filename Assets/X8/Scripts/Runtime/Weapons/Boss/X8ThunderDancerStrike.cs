using System.Collections;
using UnityEngine;

/// <summary>
/// Porte de ThunderDancerCharged.gd (o "impacto"): toca "flash" e depois a animação do raio; o dano só existe entre
/// os quadros 3 e 4 de ~12. Animator: estado "strike" com 'frameCount' quadros (padrão 13); o flash é opcional.
/// </summary>
public class X8ThunderDancerStrike : X8PlayerProjectile
{
    public int frameCount = 13;
    public string strikeState = "strike";
    bool damageOn;

    protected override void Awake() { base.Awake(); DisableDamage(); }

    protected override void OnSetup()
    {
        if (anim) anim.Play(strikeState, 0, 0f);
        if (rend) { rend.enabled = true; rend.flipX = Random.value < 0.25f; rend.flipY = Random.value is >= 0.25f and < 0.5f; }
    }

    int Frame => anim ? Mathf.FloorToInt(anim.GetCurrentAnimatorStateInfo(0).normalizedTime * frameCount) : 0;

    protected override void OnUpdate(float dt)
    {
        int f = Frame;
        if (f > 11) { DestroyProjectile(); return; }
        if (f > 2 && !damageOn && f <= 4) { EnableDamage(); damageOn = true; }
        else if (f > 4 && damageOn) { DisableDamage(); damageOn = false; }
    }

    protected override void OnHit(float hp) { }
    protected override void OnDeflect() { }
    protected override void OnScreenExit() { }
}
