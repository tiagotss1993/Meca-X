//using System;
//using UnityEngine;

///// <summary>
///// Projétil do buster (Lemon / carregados). Prefab: SpriteRenderer + Collider2D (Is Trigger) + este script.
///// O Rigidbody2D cinemático é adicionado automaticamente para os triggers funcionarem.
///// </summary>
//[RequireComponent(typeof(Collider2D))]
//public class Projectile : MonoBehaviour
//{
//    public float speed = 300f;          // pixels/s
//    public float damage = 1f;
//    public float lifetime = 1.5f;
//    public bool destroyOnHit = true;
//    public LayerMask hitMask;           // inimigos + chão/parede

//    public event Action<Projectile> Destroyed;

//    Rigidbody2D rb;
//    int direction = 1;
//    float ppu = 16f;

//    void Awake()
//    {
//        rb = GetComponent<Rigidbody2D>();
//        if (rb == null) rb = gameObject.AddComponent<Rigidbody2D>();
//        rb.bodyType = RigidbodyType2D.Kinematic;
//        rb.gravityScale = 0f;
//        GetComponent<Collider2D>().isTrigger = true;
//    }

//    public void Launch(int dir, float pixelsPerUnit)
//    {
//        direction = dir >= 0 ? 1 : -1;
//        ppu = pixelsPerUnit;
//        Vector3 s = transform.localScale;
//        s.x = Mathf.Abs(s.x) * direction;
//        transform.localScale = s;
//        Destroy(gameObject, lifetime);
//    }

//    void FixedUpdate()
//    {
//        Vector2 v = new Vector2(direction * speed / ppu, 0f);
//#if UNITY_6000_0_OR_NEWER
//        rb.linearVelocity = v;
//#else
//        rb.velocity = v;
//#endif
//    }

//    void OnTriggerEnter2D(Collider2D other)
//    {
//        if (((1 << other.gameObject.layer) & hitMask) == 0) return;

//        var target = other.GetComponentInParent<IDamageable>();
//        if (target != null) target.TakeDamage(damage, transform.position);

//        if (destroyOnHit) Destroy(gameObject);
//    }

//    void OnDestroy() => Destroyed?.Invoke(this);
//}



using System;
using UnityEngine;

/// <summary>
/// Projétil do buster (Lemon / carregados). Prefab: SpriteRenderer + Collider2D (Is Trigger) + este script.
/// O Rigidbody2D cinemático é adicionado automaticamente para os triggers funcionarem.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class Projectile : MonoBehaviour
{
    public float speed = 300f;          // pixels/s
    public float damage = 1f;
    public float lifetime = 1.5f;
    public bool destroyOnHit = true;
    public LayerMask hitMask;           // inimigos + chão/parede
    public GameObject hitEffect;        // prefab com GridSpriteAnimator (opcional)
    public float hitEffectOffsetPixels = 14f;

    public event Action<Projectile> Destroyed;

    Rigidbody2D rb;
    int direction = 1;
    float ppu = 16f;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        if (rb == null) rb = gameObject.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.gravityScale = 0f;
        GetComponent<Collider2D>().isTrigger = true;
    }

    public void Launch(int dir, float pixelsPerUnit)
    {
        direction = dir >= 0 ? 1 : -1;
        ppu = pixelsPerUnit;
        Vector3 s = transform.localScale;
        s.x = Mathf.Abs(s.x) * direction;
        transform.localScale = s;
        Destroy(gameObject, lifetime);
    }

    void FixedUpdate()
    {
        Vector2 v = new Vector2(direction * speed / ppu, 0f);
#if UNITY_6000_0_OR_NEWER
        rb.linearVelocity = v;
#else
        rb.velocity = v;
#endif
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (((1 << other.gameObject.layer) & hitMask) == 0) return;

        var target = other.GetComponentInParent<IDamageable>();
        if (target != null) target.TakeDamage(damage, transform.position);

        if (hitEffect != null)
            Instantiate(hitEffect, transform.position + new Vector3(direction * hitEffectOffsetPixels / ppu, 0f, 0f), Quaternion.identity);

        if (destroyOnHit) Destroy(gameObject);
    }

    void OnDestroy() => Destroyed?.Invoke(this);
}
