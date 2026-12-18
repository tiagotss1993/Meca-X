using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Trigger genérico que avisa quando o jogador entra/sai (usado pela plataforma do míssil).</summary>
public class X8PlatformTrigger : MonoBehaviour
{
    public LayerMask playerMask;
    public event System.Action Entered, Exited;
    void OnTriggerEnter2D(Collider2D c) { if (((1 << c.gameObject.layer) & playerMask.value) != 0) Entered?.Invoke(); }
    void OnTriggerExit2D(Collider2D c) { if (((1 << c.gameObject.layer) & playerMask.value) != 0) Exited?.Invoke(); }
}
