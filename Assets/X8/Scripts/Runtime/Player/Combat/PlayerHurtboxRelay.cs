using UnityEngine;

/// <summary>
/// "Enemy Collision Detector" do Godot: o corpo de colisão que os inimigos/projéteis enxergam e que repassa o dano ao X.
/// Coloque num objeto FILHO do player com um Collider2D (corpo 14x14 px, e DashShape 14x16 px, no layer de "Player").
/// Inimigos fazem: GetComponentInParent&lt;IDamageable&gt;().TakeDamage(...) ou acertam este collider. Desliga quando o X morre.
/// </summary>
public class PlayerHurtboxRelay : MonoBehaviour, IDamageable
{
    public PlayerController2D player;
    public Collider2D[] colliders;                       // vazio = todos os Collider2D deste objeto

    void Awake()
    {
        if (!player) player = GetComponentInParent<PlayerController2D>();
        if (colliders == null || colliders.Length == 0) colliders = GetComponents<Collider2D>();
    }

    void OnEnable() { if (player) player.Died += Deactivate; }
    void OnDisable() { if (player) player.Died -= Deactivate; }

    void Deactivate() { foreach (var c in colliders) if (c) c.enabled = false; }

    public void TakeDamage(float amount, Vector2 sourcePosition) 
    { 
        if (player) player.TakeDamage(amount, sourcePosition); 
    }
    public bool IsInvulnerable => player && player.IsInvulnerable;
    public PlayerController2D Character => player;
    public int FacingDirection => player ? player.Facing : 1;
    public void AddConveyorBeltSpeed(float speed) { if (player) player.BonusVelocity.x += speed; }
    public void ReduceConveyorBeltSpeed(float speed) { if (player) player.BonusVelocity.x -= speed; }
}
