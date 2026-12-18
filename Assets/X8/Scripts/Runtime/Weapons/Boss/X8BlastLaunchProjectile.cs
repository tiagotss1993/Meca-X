using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Porte de BlastLaunchProjectile.gd: granada que quica até 3 vezes (gravidade 700 após 0,15 s), herda parte da
/// velocidade do X e explode no impacto/ao fim dos quiques. Cria 'explosion' (X8IntenseExplosion).
/// O normal do quique vem de Collider2D.Distance contra o cenário tocado.
/// </summary>
public class X8BlastLaunchProjectile : X8PlayerProjectile
{
    [Header("Blast Launcher")]
    public X8IntenseExplosion explosion;
    public int maxBounces = 3;
    public ParticleSystem trail;
    public AudioSource bounceSound;
    int bounces;
    float lastBounce;
    Vector2 lastSpeed;
    Collider2D selfCol;

    protected override void Awake() { base.Awake(); selfCol = GetComponent<Collider2D>(); }

    protected override void OnSetup()
    {
        Vector2 playerSpeed = Vector2.zero;
        var pc = X8GameManager.Player;
        if (pc)
        {
            playerSpeed.x = pc.HorizontalSpeed;                  // px/s
            float ySpeed = -pc.VerticalSpeed / 3f;               // Unity y-up -> Godot y-down
            if (ySpeed < 0f) playerSpeed.y = ySpeed;
        }
        velocityPx = new Vector2(200f * direction + playerSpeed.x / 2f, playerSpeed.y);
    }

    protected override void OnUpdate(float dt)
    {
        if (!ending)
        {
            if (timer > 0.15f) ProcessGravity(dt, 700f);
            if (bounces >= maxBounces) Explode();
        }
        RotateToVelocity();
        lastSpeed = velocityPx;
        if (ending && timer > 0.5f) DestroyProjectile();
    }

    protected override void OnHitScenery(Collider2D ground)
    {
        if (ending || timer <= lastBounce + 0.017f) return;
        var d = selfCol.Distance(ground);
        Vector2 n = d.isValid ? d.normal : Vector2.up;
        Vector2 nG = new Vector2(n.x, -n.y);                      // normal no padrão Godot (y-down)
        lastSpeed = lastSpeed - 2f * Vector2.Dot(lastSpeed, nG) * nG;      // Vector2.bounce
        velocityPx = new Vector2(lastSpeed.x / 2f, lastSpeed.y / 1.5f);
        bounces++; lastBounce = timer;
        if (bounces < maxBounces && bounceSound) { bounceSound.pitch = Random.Range(0.9f, 1.1f); bounceSound.Play(); }
    }

    protected override void OnDeflect() { Explode(); }
    protected override void OnHit(float hp) { Explode(); }

    void Explode()
    {
        if (ending) return;
        Stop();
        SpawnExplosion(explosion, transform.position, direction, ppu);
        DisableVisuals();
        if (trail) trail.Stop();
        ending = true;
    }

    public static void SpawnExplosion(X8IntenseExplosion prefab, Vector3 pos, int dir, float ppu)
    {
        if (!prefab) return;
        var e = Instantiate(prefab, pos, Quaternion.identity);
        e.Launch(dir, ppu);
    }
}
