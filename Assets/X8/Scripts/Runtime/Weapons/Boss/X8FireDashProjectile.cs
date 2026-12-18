using System;
using UnityEngine;

/// <summary>
/// Porte de FireDash.gd (projétil) + FireDashCharged.gd: a "chama" que acompanha o jogador durante o dash.
/// É filho do jogador. Dá dano uma vez por alvo; se o alvo sobrevive (ou a chama é "defletida"), dispara Finished
/// e a arma faz o recuo. O collider fica 21 px à frente e a chama gira +-35 graus conforme o dash vertical.
/// Prefab: SpriteRenderer(+Animator) + Collider2D trigger (offset x +21 px, virado p/ a direita) + este script.
/// </summary>
public class X8FireDashProjectile : X8PlayerProjectile
{
    public ParticleSystem fire;
    public float destroyDelay = 0.45f;
    public event Action Finished;
    [HideInInspector] public float dashVerticalPx;          // px/s, y para baixo (definido pela arma)
    bool emittedFinish, finished;
    int facing = 1;

    protected override void OnSetup() { facing = direction; }

    public void SetVisualDirection(int dir)
    {
        if (dir == 0 || dir == facing) return;
        facing = dir; direction = dir;
        var tr = sprite ? sprite : (rend ? rend.transform : transform);
        var s = tr.localScale; s.x = Mathf.Abs(s.x) * dir; tr.localScale = s;
    }

    protected override void OnUpdate(float dt)
    {
        velocityPx = Vector2.zero;
        if (finished) return;
        float z = 0f;
        if (dashVerticalPx > 0f) z = facing > 0 ? -35f : 35f;           // para baixo
        else if (dashVerticalPx < 0f) z = facing > 0 ? 35f : -35f;      // para cima
        transform.localRotation = Quaternion.Euler(0f, 0f, z);
    }

    protected override void OnHit(float targetRemainingHp) { if (targetRemainingHp > 0f) EmitFinish(); }
    protected override void OnDeflect() { EmitFinish(); }               // DefaultDeflectable.deflect -> _OnDeflect
    protected override void OnScreenExit() { }

    void EmitFinish() { if (emittedFinish) return; emittedFinish = true; Finished?.Invoke(); }

    public void Finish()
    {
        if (finished) return;
        finished = true; ending = true;
        DisableDamage();
        if (fire) fire.Stop();
        if (rend) rend.enabled = false;
        Destroy(gameObject, destroyDelay);
    }

    public virtual void Explode() { }
}
