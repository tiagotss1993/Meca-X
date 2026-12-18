using System.Collections;
using UnityEngine;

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
