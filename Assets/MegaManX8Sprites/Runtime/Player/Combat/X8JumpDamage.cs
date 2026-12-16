using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// JumpDamage.gd (cabeça Icarus): ao pular surge um escudo que causa dano (5) nos inimigos tocados, uma vez cada.
/// Começa DESATIVADO (cabeça Icarus chama Activate(); cabeça Hermes chama Deactivate()). Duração máxima 0.65 s;
/// termina ao encostar no chão ou quando a subida acaba (depois de 0.15 s).
/// Cria sozinho um CapsuleCollider2D trigger (raio 40 px, altura 4 px do .tscn) num filho "DamageArea".
/// O efeito visual (area_shield, 70x80 px) é opcional: arraste um GameObject com SpriteRenderer/Animator em "effect".
/// </summary>
public class X8JumpDamage : MonoBehaviour
{
    public PlayerController2D player;
    public X8PaletteRecolor recolor;
    public bool active = false;
    public float duration = 0.65f;
    public int damageValue = 5;                          // JumpDamage.tscn (script: 3)
    public GameObject effect;
    public float effectOffsetPixels = 3f;
    public float pixelsPerUnit = 16f;
    public Vector2 areaSizePixels = new Vector2(80f, 84f);   // cápsula raio 40 x altura 4 (vertical): 80 x 84

    float timer;
    bool executing;
    CapsuleCollider2D area;
    readonly HashSet<Collider2D> inside = new HashSet<Collider2D>();
    readonly HashSet<IDamageable> damaged = new HashSet<IDamageable>();

    public void Activate() { active = true; }
    public void Deactivate() { active = false; if (executing) End(); }

    void Awake()
    {
        if (!player) player = GetComponent<PlayerController2D>();
        if (!recolor) recolor = GetComponent<X8PaletteRecolor>();
        var go = new GameObject("DamageArea");
        go.transform.SetParent(transform, false);
        area = go.AddComponent<CapsuleCollider2D>();
        area.isTrigger = true;
        area.direction = CapsuleDirection2D.Vertical;
        area.size = areaSizePixels / pixelsPerUnit;
        area.enabled = false;
        go.AddComponent<Relay>().owner = this;
        if (effect) effect.SetActive(false);
    }

    void OnEnable() { if (player) { player.Jumped += OnJump; player.Died += Deactivate; } }
    void OnDisable() { if (player) { player.Jumped -= OnJump; player.Died -= Deactivate; } }

    void OnJump() { if (active && !executing) Begin(); }

    void Begin()
    {
        executing = true; timer = 0f;
        damaged.Clear(); inside.Clear();
        area.enabled = true;
        if (effect)
        {
            effect.SetActive(true);
            var p = effect.transform.localPosition; p.x = effectOffsetPixels / pixelsPerUnit * player.Facing; effect.transform.localPosition = p;
        }
    }

    void Update()
    {
        if (!executing) return;
        timer += Time.deltaTime;
        foreach (var c in inside) if (c) Hit(c);
        if (timer > 0.15f && (player.IsGrounded || player.VerticalSpeed <= 0f)) End();    // vertical_speed >= 0 no Godot = caindo
        else if (timer > duration) End();
    }

    void End()
    {
        executing = false;
        area.enabled = false;
        inside.Clear(); damaged.Clear();
        if (effect) effect.SetActive(false);
        if (recolor) recolor.Flash(0.05f);               // _Interrupt: character.flash()
    }

    void Hit(Collider2D c)
    {
        var d = c.GetComponentInParent<IDamageable>();
        if (d == null || ReferenceEquals(d, player) || damaged.Contains(d)) return;
        damaged.Add(d);
        d.TakeDamage(damageValue, transform.position);
    }

    class Relay : MonoBehaviour
    {
        public X8JumpDamage owner;
        void OnTriggerEnter2D(Collider2D c) { if (owner.executing) { owner.inside.Add(c); } }
        void OnTriggerExit2D(Collider2D c) { owner.inside.Remove(c); }
    }
}
