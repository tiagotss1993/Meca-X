using System.Collections;
using UnityEngine;

/// <summary>
/// Porte de DarkArrow.gd: flecha a 420 px/s que, por 0,4 s, vira devagar em direção ao inimigo mais próximo
/// (X8TargetTracker no filho "tracker", gatilho circular r≈78 px à frente) e cai com gravidade depois de 0,3 s.
/// Ao bater no cenário: para e some (azul transparente) em 2 s. Ignora escudos.
/// </summary>
public class X8DarkArrow : X8PlayerProjectile
{
    [Header("Dark Arrow")]
    public const float Speed = 420f;
    public float trackingTime = 0.4f;
    public float trackerUpdateInterval = 0.2f;
    public X8TargetTracker tracker;

    Transform target;
    float trackTimer;
    bool dead;

    protected override void Awake() { base.Awake(); breakGuards = true; if (!tracker) tracker = GetComponentInChildren<X8TargetTracker>(); }

    protected override void OnSetup() { velocityPx.x = Speed * direction; }
    protected override void OnPopIn() { }

    protected override void OnHitScenery(Collider2D ground) { if (!dead) { if (rend) rend.enabled = true; Fade(); } }

    protected override void OnUpdate(float dt)
    {
        if (dead) return;
        RotateToVelocity();
        if (timer > popInTime && rend && !rend.enabled && !ending) rend.enabled = true;
        GoAfterNearestTarget(dt);
        if (timer > 0.3f && !ending) ProcessGravity(dt * 0.85f);
    }

    void GoAfterNearestTarget(float dt)
    {
        if (!ending && target == null && tracker)
        {
            trackTimer += dt;
            if (trackTimer > trackerUpdateInterval) { target = tracker.GetClosestTarget(); trackTimer = 0f; }
        }
        if (!IsTracking()) return;
        Vector2 dir = AngleBetween(target, transform);
        Vector2 targetSpeed = dir * Speed;
        float cur = Mathf.Atan2(velocityPx.y, velocityPx.x), tgt = Mathf.Atan2(targetSpeed.y, targetSpeed.x);
        float na = Mathf.LerpAngle(cur * Mathf.Rad2Deg, tgt * Mathf.Rad2Deg, dt * 10f) * Mathf.Deg2Rad;
        velocityPx = new Vector2(Mathf.Cos(na), Mathf.Sin(na)) * Speed;
    }

    bool IsTracking()
    {
        if (timer > trackingTime || ending) return false;
        if (target)
        {
            var a = target.GetComponentInParent<X8Actor>();
            if (a == null || a.currentHealth > 0f) return true;
            target = null;
        }
        return false;
    }

    protected override void OnHit(float hp) { base.OnHit(hp); ending = true; }
    public override void Deflect(GameObject by) { }                       // não é desviada

    void Fade()
    {
        dead = true; ending = true; active = false; Stop(); DisableDamage();
        StartCoroutine(FadeOut());
    }

    IEnumerator FadeOut()
    {
        if (rend) rend.color = new Color(1, 1, 1, 0.5f);
        for (float t = 0; t < 2f; t += Time.deltaTime)
        {
            if (rend) rend.color = Color.Lerp(new Color(1, 1, 1, 0.5f), new Color(0, 0, 1, 0), t / 2f);
            yield return null;
        }
        DestroyProjectile();
    }
}

/// <summary>
/// Porte de DarkArrowCharged.gd: tiro carregado, sem gravidade. Procura alvo no tracker do lado para onde o X olha
/// (left_tracker/right_tracker) e voa reto até ele a 420 px/s; sem alvo, segue reto.
/// </summary>
public class X8DarkArrowCharged : X8PlayerProjectile
{
    public X8TargetTracker leftTracker, rightTracker;
    bool tracking;

    protected override void Awake() { base.Awake(); breakGuards = true; }

    protected override void OnUpdate(float dt)
    {
        if (!tracking) Track();
    }

    void Track()
    {
        var first = direction > 0 ? rightTracker : leftTracker;
        var t = first ? first.GetClosestTarget() : null;
        if (t) { Vector2 d = AngleBetween(t, transform); velocityPx = d * 420f; }
        else velocityPx = new Vector2(420f * direction, 0f);
        RotateToVelocity();
        tracking = true;
    }

    protected override void OnHit(float hp) { }                            // atravessa (_OnHit vazio)
    public override void Deflect(GameObject by) { }
}
