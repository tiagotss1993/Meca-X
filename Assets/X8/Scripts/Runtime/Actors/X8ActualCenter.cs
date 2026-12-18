using System;
using UnityEngine;

/// <summary>Porte de actual_center.gd: repassa dano para outro ator (ex.: um corpo grande com centro real).</summary>
public class X8ActualCenter : MonoBehaviour, IDamageable
{
    public X8Actor damageTarget;
    public void TakeDamage(float amount, Vector2 sourcePosition)
    {
        if (damageTarget) damageTarget.Damage(amount, this);
        else Debug.LogError("X8ActualCenter: sem alvo de dano", this);
    }
}
