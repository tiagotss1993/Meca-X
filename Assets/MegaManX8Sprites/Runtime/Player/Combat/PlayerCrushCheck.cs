using UnityEngine;

/// <summary>
/// CrushCheck.gd: se dois raios opostos (cima+baixo ou esquerda+direita) acertam o cenário ao mesmo tempo, o X é esmagado
/// (zero_health -> player.Kill()). Raios do Player.tscn (px): vertical 15 para cima e para baixo da origem; horizontal 7 para
/// cada lado a 8 px acima da origem. Desligado enquanto estiver numa montaria (player.IsRiding) ou sem colisão.
/// </summary>
public class PlayerCrushCheck : MonoBehaviour
{
    public PlayerController2D player;
    public LayerMask mask;                               // cenário (collision_mask 257 = camadas 1 e 9)
    public bool active = true;
    public float verticalLength = 15f;
    public float horizontalLength = 7f;
    public float horizontalHeight = 8f;                  // px acima da origem
    public float pixelsPerUnit = 16f;
    public bool debugLog;

    void Awake() { if (!player) player = GetComponent<PlayerController2D>(); }

    void FixedUpdate()
    {
        if (!active || player == null || player.CurrentHealth <= 0f || player.IsRiding || player.ForcedMovement) return;
        Vector2 o = transform.position;
        float v = verticalLength / pixelsPerUnit, h = horizontalLength / pixelsPerUnit, hy = horizontalHeight / pixelsPerUnit;

        bool vertical = Hit(o, Vector2.up, v) && Hit(o, Vector2.down, v);
        Vector2 mid = o + Vector2.up * hy;
        bool horizontal = Hit(mid, Vector2.left, h) && Hit(mid, Vector2.right, h);

        if (vertical || horizontal)
        {
            if (debugLog) Debug.Log("CRUSH DETECTED");
            active = false;
            player.Kill();
        }
    }

    bool Hit(Vector2 origin, Vector2 dir, float len) => Physics2D.Raycast(origin, dir, len, mask).collider != null;

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.green;
        Vector3 o = transform.position, mid = o + Vector3.up * (horizontalHeight / pixelsPerUnit);
        Gizmos.DrawLine(o, o + Vector3.up * verticalLength / pixelsPerUnit);
        Gizmos.DrawLine(o, o + Vector3.down * verticalLength / pixelsPerUnit);
        Gizmos.DrawLine(mid, mid + Vector3.left * horizontalLength / pixelsPerUnit);
        Gizmos.DrawLine(mid, mid + Vector3.right * horizontalLength / pixelsPerUnit);
    }
}
