using System.Collections;
using UnityEngine;

/// <summary>Porte de PhysicsParticle.gd: estilhaço com Rigidbody2D, quadro/rotação aleatórios, some depois de N quiques.</summary>
[RequireComponent(typeof(Rigidbody2D))]
public class X8PhysicsParticle : MonoBehaviour
{
    public Sprite[] frames;               // number_of_frames
    public int maxBounces = 2;
    public SpriteRenderer spriteRenderer;
    bool falling; int bounces; Rigidbody2D rb;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        if (!spriteRenderer) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        if (frames != null && frames.Length > 0) spriteRenderer.sprite = frames[Random.Range(0, frames.Length)];
        maxBounces += Random.Range(0, 2);
        spriteRenderer.transform.Rotate(0f, 0f, -Random.value * 3.2f * Mathf.Rad2Deg);
    }

    void Update()
    {
        if (bounces >= maxBounces) { Destroy(gameObject); return; }
        float vy = rb.linearVelocity.y;                      // Unity: y para cima (Godot: invertido)
        if (!falling && vy < 0f) falling = true;
        if (falling && vy > 0f) { falling = false; bounces++; }
    }
}
