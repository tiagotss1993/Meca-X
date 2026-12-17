using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Porte de Tracker.gd (Area2D que lista inimigos). Coloque num filho com Collider2D "Is Trigger".
/// GetClosestTarget() devolve o alvo vivo mais próximo (ou o filho "actual_center" dele, se existir).
/// Colisão: ajuste a Layer Collision Matrix / 'targetMask' para pegar só inimigos.
/// </summary>
public class X8TargetTracker : MonoBehaviour
{
    public bool active = true;
    public LayerMask targetMask = ~0;
    readonly List<Collider2D> targets = new List<Collider2D>();

    void OnTriggerEnter2D(Collider2D c) { if (active && ((1 << c.gameObject.layer) & targetMask) != 0 && !targets.Contains(c)) targets.Add(c); }
    void OnTriggerExit2D(Collider2D c) { targets.Remove(c); }

    static bool IsAlive(Collider2D c)
    {
        if (!c) return false;
        if (c.name.Contains("Lamp")) return true;
        var a = c.GetComponentInParent<X8Actor>();
        return a == null || a.currentHealth > 0f;
    }

    static Transform CenterOf(Collider2D c)
    {
        var center = c.transform.Find("actual_center");
        return center ? center : c.transform;
    }

    public Transform GetClosestTarget()
    {
        if (!active) return null;
        Transform best = null; float bestD = float.MaxValue;
        targets.RemoveAll(t => !IsAlive(t));
        foreach (var t in targets)
        {
            var tr = CenterOf(t);
            float d = Vector2.Distance(transform.position, tr.position);
            if (d < bestD) { bestD = d; best = tr; }
        }
        return best;
    }
}
