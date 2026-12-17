using System;
using UnityEngine;

/// <summary>
/// Zona de limite da câmera (CameraLimits.gd).
///
/// Monte assim:
///  - GameObject com BoxCollider2D (Is Trigger) numa layer incluída em CameraController2D.zoneMask.
///    Esse colisor é o "detector": a zona fica ativa enquanto o jogador está dentro dele.
///  - Os limites que a câmera respeita vêm de limitsRect (um BoxCollider2D qualquer, normalmente
///    maior ou igual ao detector). Se ficar vazio, usa o próprio colisor da zona.
///  - Várias zonas sobrepostas são unidas (menor left/top, maior right/bottom), como no original.
/// </summary>
[RequireComponent(typeof(BoxCollider2D))]
public class CameraLimitZone : MonoBehaviour
{
    public BoxCollider2D limitsRect;
    public bool disabled;
    public bool debug;

    /// <summary>Disparado sempre que a câmera lê os limites (usado pelo DoorCameraLink).</summary>
    public event Action Accessed;

    BoxCollider2D detector;
    bool canBeDisabled = true;

    void Awake()
    {
        detector = GetComponent<BoxCollider2D>();
        detector.isTrigger = true;
        if (limitsRect == null) limitsRect = detector;
    }

    Bounds B => (limitsRect != null ? limitsRect : GetComponent<BoxCollider2D>()).bounds;

    public float Left   { get { Accessed?.Invoke(); return B.min.x; } }
    public float Right  { get { Accessed?.Invoke(); return B.max.x; } }
    public float Top    { get { Accessed?.Invoke(); return B.max.y; } }   // Unity: y para cima
    public float Bottom { get { Accessed?.Invoke(); return B.min.y; } }

    public Vector2 Center => B.center;

    public void Disable()
    {
        if (!canBeDisabled) return;
        disabled = true;
        Log("disabled");
    }

    public void Enable()
    {
        disabled = false;
        // reinicia o detector para o OnTrigger voltar a contar (collider.disabled true -> false)
        detector.enabled = false;
        detector.enabled = true;
        Log("enabled");
    }

    /// <summary>enable_and_translate: ativa, trava o desativamento e faz a câmera transicionar.</summary>
    public void EnableAndTranslate(CameraController2D cam)
    {
        Enable();
        canBeDisabled = false;
        cam.StartDoorTranslate(this, false);
    }

    /// <summary>enable_and_update: reativa e atualiza os limites sem transição.</summary>
    public void EnableAndUpdate(CameraController2D cam)
    {
        if (!disabled) return;
        Enable();
        cam.UpdateAreaLimits(this);
    }

    void Log(string msg) { if (debug) Debug.Log($"CameraZone {name}: {msg}"); }

    void OnDrawGizmos()
    {
        var c = GetComponent<BoxCollider2D>();
        if (!c) return;
        Gizmos.color = disabled ? new Color(1, 0, 0, 0.6f) : new Color(0, 1, 1, 0.6f);
        var r = limitsRect ? limitsRect : c;
        Gizmos.DrawWireCube(r.bounds.center, r.bounds.size);

        Gizmos.color = new Color(1, 0.7330102f, 0, 0.3137255f);
        Gizmos.DrawCube(r.bounds.center, r.bounds.size);
    }
}
