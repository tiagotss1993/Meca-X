using UnityEngine;

/// <summary>
/// Escada. (O jogo original em Godot não tem escada; esta parte é nova.)
///
/// Monte assim:
///  - GameObject com BoxCollider2D marcado como Is Trigger, numa layer incluída em
///    PlayerController2D.ladderMask. O topo do trigger deve ficar na altura do chão de cima.
///  - topPlatform (opcional, mas recomendado): colisor sólido/one-way fino na altura do topo,
///    para o jogador poder ficar em pé em cima da escada. Ele é ignorado enquanto o jogador sobe/desce.
///  - Esse colisor da plataforma deve estar numa layer de groundMask.
/// </summary>
[RequireComponent(typeof(BoxCollider2D))]
public class Ladder : MonoBehaviour
{
    public Collider2D topPlatform;

    BoxCollider2D trigger;

    void Awake()
    {
        trigger = GetComponent<BoxCollider2D>();
        trigger.isTrigger = true;
    }

    public float CenterX => (trigger != null ? trigger : GetComponent<BoxCollider2D>()).bounds.center.x;
    public float TopY => (trigger != null ? trigger : GetComponent<BoxCollider2D>()).bounds.max.y;
    public float BottomY => (trigger != null ? trigger : GetComponent<BoxCollider2D>()).bounds.min.y;
}
