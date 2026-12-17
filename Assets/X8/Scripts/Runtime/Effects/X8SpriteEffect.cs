using System;
using UnityEngine;

/// <summary>
/// Porte de SpriteEffect.gd: efeito de sprite-sheet. O objeto na cena é o EMISSOR (deixe o SpriteRenderer desligado);
/// Emit(scaleX) cria uma cópia na raiz da cena que anima os quadros e se destrói (one shot) ou repete.
/// Use 'frames' = os sprites fatiados do sheet (hframes*vframes do Godot), na ordem.
/// </summary>
public class X8SpriteEffect : MonoBehaviour
{
    public Sprite[] frames;
    public float maxDuration;
    public float animationSpeed = 40f;       // quadros/s
    public bool oneShot;
    [Range(0, 1)] public float horizontalFlipChance, verticalFlipChance;
    public bool copyRotation;

    // estado da cópia
    [HideInInspector] public bool actualParticle;
    [HideInInspector] public X8SpriteEffect emitter;
    float animSpeed, currentFrame, timer;
    bool cloneOneShot;
    SpriteRenderer sr;

    public event Action EmitEvent, FinishedAnimation, MaxTimeReached, Destroyed;

    void Awake() { sr = GetComponent<SpriteRenderer>(); }

    public X8SpriteEffect Emit(int scaleX = 1)
    {
        timer = 0f;
        Vector3 local = transform.localPosition;
        Vector3 pos = transform.parent ? transform.parent.TransformPoint(new Vector3(local.x * (scaleX < 0 ? -1 : 1), local.y, local.z)) : transform.position;
        var go = Instantiate(gameObject, pos, transform.rotation);
        var p = go.GetComponent<X8SpriteEffect>();
        p.actualParticle = true; p.emitter = this; p.cloneOneShot = oneShot; p.animSpeed = animationSpeed; p.currentFrame = 0f;
        var s = go.transform.localScale; s.x = Mathf.Abs(transform.lossyScale.x) * (scaleX < 0 ? -1 : 1); s.y = transform.lossyScale.y; go.transform.localScale = s;
        var psr = go.GetComponent<SpriteRenderer>();
        psr.enabled = true;
        if (frames != null && frames.Length > 0) psr.sprite = frames[0];
        var snd = go.GetComponentInChildren<AudioSource>(); if (snd) snd.Play();
        if (horizontalFlipChance > 0f) psr.flipX = UnityEngine.Random.value <= horizontalFlipChance;
        if (verticalFlipChance > 0f) psr.flipY = UnityEngine.Random.value <= verticalFlipChance;
        if (copyRotation) go.transform.rotation = transform.rotation;
        EmitEvent?.Invoke();
        return p;
    }

    void FixedUpdate()
    {
        if (!actualParticle || animSpeed <= 0.99f || GamePause.IsPaused) return;
        float dt = Time.fixedDeltaTime;
        timer += dt;
        ProcessFrames(dt);
        if (maxDuration > 0f && timer > maxDuration) { Signal(e => e.MaxTimeReached?.Invoke()); DestroyEffect(); }
    }

    void ProcessFrames(float dt)
    {
        int n = frames != null ? frames.Length : 0;
        if (n == 0) return;
        currentFrame += dt * animSpeed;
        if (currentFrame >= n)
        {
            if (cloneOneShot) { DestroyEffect(); return; }
            Signal(e => e.FinishedAnimation?.Invoke());
            currentFrame = 0f;
        }
        sr.sprite = frames[Mathf.Clamp((int)Mathf.Floor(currentFrame), 0, n - 1)];
    }

    void Signal(Action<X8SpriteEffect> a) { if (emitter) a(emitter); }

    public void StopEmission() { if (actualParticle) DestroyEffect(); }

    void DestroyEffect() { Signal(e => e.Destroyed?.Invoke()); Destroy(gameObject); }
}
