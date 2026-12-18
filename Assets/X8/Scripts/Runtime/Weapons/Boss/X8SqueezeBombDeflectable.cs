using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Deflectable.gd da SqueezeBomb: filho com collider (layer de projétil) que repassa a deflexão à bomba.</summary>
public class X8SqueezeBombDeflectable : MonoBehaviour, IX8Deflectable
{
    public X8SqueezeBomb bomb;
    public bool BreakGuards => true;
    void Awake() { if (!bomb) bomb = GetComponentInParent<X8SqueezeBomb>(); }
    public void Deflect(GameObject by) { if (bomb) bomb.DeflectedByShield(); }
}
