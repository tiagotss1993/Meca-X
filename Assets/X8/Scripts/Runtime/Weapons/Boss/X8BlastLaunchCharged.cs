using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Porte de BlastLaunchCharged.gd: míssil que nasce 32 px à frente e acelera de 0 a 540 px/s em 1,75 s (ease-out);
/// explode ao bater no cenário, parar de andar ou acertar/ser desviado.
/// </summary>
public class X8BlastLaunchCharged : X8PlayerProjectile
{
    public X8IntenseExplosion explosion;
    Vector3 lastPos;

    protected override void OnSetup()
    {
        transform.position += Vector3.right * (32f / ppu * direction);
        StartCoroutine(Accelerate());
        lastPos = transform.position;
    }

    IEnumerator Accelerate()
    {
        const float total = 1.75f; float max = 540f * direction;
        for (float t = 0; t < total; t += Time.fixedDeltaTime)
        {
            float k = 1f - Mathf.Pow(1f - t / total, 2f);       // EASE_OUT
            velocityPx.x = max * k;
            yield return new WaitForFixedUpdate();
        }
        velocityPx.x = max;
    }

    protected override void OnHitScenery(Collider2D ground) { if (timer > 0.2f) Explode(); }

    protected override void OnUpdate(float dt)
    {
        if (timer > 0.2f && Mathf.Abs(transform.position.x - lastPos.x) < 0.0001f) Explode();
        lastPos = transform.position;
    }

    protected override void OnDeflect() { Explode(); }
    protected override void OnHit(float hp) { Explode(); }

    void Explode()
    {
        X8BlastLaunchProjectile.SpawnExplosion(explosion, transform.position, direction, ppu);
        DestroyProjectile();
    }
}
