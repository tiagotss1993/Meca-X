using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Porte de BlastLaunchProjectile.gd: granada que quica até 3 vezes (gravidade 700 após 0,15 s), herda parte da
/// velocidade do X e explode no impacto/ao fim dos quiques. Cria 'explosion' (X8IntenseExplosion).
/// O normal do quique vem de Collider2D.Distance contra o cenário tocado.
/// </summary>
public class X8BlastLaunchProjectile : X8PlayerProjectile
{
    [Header("Blast Launcher")]
    public X8IntenseExplosion explosion;
    public int maxBounces = 3;
    public ParticleSystem trail;
    public AudioSource bounceSound;
    int bounces;
    float lastBounce;
    Vector2 lastSpeed;
    Collider2D selfCol;

    protected override void Awake() { base.Awake(); selfCol = GetComponent<Collider2D>(); }

    protected override void OnSetup()
    {
        Vector2 playerSpeed = Vector2.zero;
        var pc = X8GameManager.Player;
        if (pc)
        {
            playerSpeed.x = pc.HorizontalSpeed;                  // px/s
            float ySpeed = -pc.VerticalSpeed / 3f;               // Unity y-up -> Godot y-down
            if (ySpeed < 0f) playerSpeed.y = ySpeed;
        }
        velocityPx = new Vector2(200f * direction + playerSpeed.x / 2f, playerSpeed.y);
    }

    protected override void OnUpdate(float dt)
    {
        if (!ending)
        {
            if (timer > 0.15f) ProcessGravity(dt, 700f);
            if (bounces >= maxBounces) Explode();
        }
        RotateToVelocity();
        lastSpeed = velocityPx;
        if (ending && timer > 0.5f) DestroyProjectile();
    }

    protected override void OnHitScenery(Collider2D ground)
    {
        if (ending || timer <= lastBounce + 0.017f) return;
        var d = selfCol.Distance(ground);
        Vector2 n = d.isValid ? d.normal : Vector2.up;
        Vector2 nG = new Vector2(n.x, -n.y);                      // normal no padrão Godot (y-down)
        lastSpeed = lastSpeed - 2f * Vector2.Dot(lastSpeed, nG) * nG;      // Vector2.bounce
        velocityPx = new Vector2(lastSpeed.x / 2f, lastSpeed.y / 1.5f);
        bounces++; lastBounce = timer;
        if (bounces < maxBounces && bounceSound) { bounceSound.pitch = Random.Range(0.9f, 1.1f); bounceSound.Play(); }
    }

    protected override void OnDeflect() { Explode(); }
    protected override void OnHit(float hp) { Explode(); }

    void Explode()
    {
        if (ending) return;
        Stop();
        SpawnExplosion(explosion, transform.position, direction, ppu);
        DisableVisuals();
        if (trail) trail.Stop();
        ending = true;
    }

    public static void SpawnExplosion(X8IntenseExplosion prefab, Vector3 pos, int dir, float ppu)
    {
        if (!prefab) return;
        var e = Instantiate(prefab, pos, Quaternion.identity);
        e.Launch(dir, ppu);
    }
}

/// <summary>
/// Porte de BlastLaunchCharged.gd: míssil que nasce 32 px à frente e acelera de 0 a 540 px/s em 1,75 s (ease-out);
/// explode ao bater no cenário, parar de andar ou acertar/ser desviado.
/// </summary>
public class X8BlastLaunchCharged : X8PlayerProjectile
{
    public X8IntenseExplosion explosion;
    Vector3 lastPos;

    protected override void OnSetup()
    {
        transform.position += Vector3.right * (32f / ppu * direction);
        StartCoroutine(Accelerate());
        lastPos = transform.position;
    }

    IEnumerator Accelerate()
    {
        const float total = 1.75f; float max = 540f * direction;
        for (float t = 0; t < total; t += Time.fixedDeltaTime)
        {
            float k = 1f - Mathf.Pow(1f - t / total, 2f);       // EASE_OUT
            velocityPx.x = max * k;
            yield return new WaitForFixedUpdate();
        }
        velocityPx.x = max;
    }

    protected override void OnHitScenery(Collider2D ground) { if (timer > 0.2f) Explode(); }

    protected override void OnUpdate(float dt)
    {
        if (timer > 0.2f && Mathf.Abs(transform.position.x - lastPos.x) < 0.0001f) Explode();
        lastPos = transform.position;
    }

    protected override void OnDeflect() { Explode(); }
    protected override void OnHit(float hp) { Explode(); }

    void Explode()
    {
        X8BlastLaunchProjectile.SpawnExplosion(explosion, transform.position, direction, ppu);
        DestroyProjectile();
    }
}

/// <summary>
/// Porte de IntenseExplosion.gd: explosão com dano contínuo (a cada 0,064 s). Animator: "intro" → "loop" (0,45 s) → "loop_end".
/// Dura ~1 s. Luz e som opcionais.
/// </summary>
public class X8IntenseExplosion : X8PlayerProjectile
{
    public float interval = 0.064f;
    public string introState = "intro", loopState = "loop", endState = "loop_end";
    public float introDuration = 0.3f;                       // duração do clip "intro" (Godot: animation.has_finished_last)
    public AudioSource sound;
    readonly List<Collider2D> targets = new List<Collider2D>();
    float damageTimer;
    bool endingAnim;

    protected override void OnSetup()
    {
        if (anim) anim.Play(introState, 0, 0f);
        if (rend) rend.enabled = true;
        if (sound) { sound.pitch = Random.Range(0.725f, 0.775f); sound.Play(); }
    }

    protected override void OnPopIn() { }

    protected override void OnUpdate(float dt)
    {
        if (!endingAnim)
        {
            damageTimer += dt;
            if (damageTimer > interval) { DamageList(); damageTimer = 0f; }
        }
        if (attackStage == 0 && timer > introDuration) { if (anim) anim.Play(loopState); NextAttackStage(); }
        else if (attackStage == 1 && timer > 0.45f)
        {
            if (anim) anim.Play(endState);
            DisableDamage(); endingAnim = true; NextAttackStage();
        }
        else if (attackStage == 2 && timer > 1f) DestroyProjectile();
    }

    void DamageList()
    {
        targets.RemoveAll(t => !t);
        foreach (var t in targets)
        {
            var a = t.GetComponentInParent<X8Actor>();
            if (a) a.Damage(damage, this); else t.GetComponentInParent<IDamageable>()?.TakeDamage(damage, transform.position);
        }
    }

    protected override void HitTarget(Collider2D other) { if (!targets.Contains(other)) targets.Add(other); }
    protected override void LeaveTarget(Collider2D other) { targets.Remove(other); }
    protected override void OnHit(float hp) { }
    protected override void OnDeflect() { }
    protected override void OnScreenExit() { }
}

/// <summary>
/// Porte de platform.gd: o míssil carregado vira plataforma em que o X "surfa". Coloque num filho com um collider SÓLIDO
/// ('solid') e dois triggers: 'insideArea' (corpo do míssil) e 'surfZone' (faixa acima). Sólido só quando o X está na zona
/// de surf e NÃO dentro do míssil. Dá a conquista SURFEDONMISSILE após 6 s.
/// </summary>
public class X8BlastPlatform : MonoBehaviour
{
    public Collider2D solid;
    public LayerMask playerMask;
    public X8PlatformTrigger insideArea, surfZone;
    bool inside, inSurf;
    Coroutine achievementRoutine;

    void Awake()
    {
        if (solid) solid.enabled = false;
        if (insideArea) { insideArea.playerMask = playerMask; insideArea.Entered += () => { inside = true; Refresh(); }; insideArea.Exited += () => { inside = false; Refresh(); }; }
        if (surfZone) { surfZone.playerMask = playerMask; surfZone.Entered += () => { inSurf = true; Refresh(); }; surfZone.Exited += () => { inSurf = false; Refresh(); }; }
    }

    void Refresh()
    {
        if (inSurf && !inside)
        {
            if (solid) solid.enabled = true;
            if (achievementRoutine == null) achievementRoutine = StartCoroutine(Achievement());
        }
        else
        {
            if (solid) solid.enabled = false;
            if (achievementRoutine != null) { StopCoroutine(achievementRoutine); achievementRoutine = null; }
        }
    }

    IEnumerator Achievement() { yield return new WaitForSeconds(6f); X8Achievements.Unlock("SURFEDONMISSILE"); }
}

/// <summary>Trigger genérico que avisa quando o jogador entra/sai (usado pela plataforma do míssil).</summary>
public class X8PlatformTrigger : MonoBehaviour
{
    public LayerMask playerMask;
    public event System.Action Entered, Exited;
    void OnTriggerEnter2D(Collider2D c) { if (((1 << c.gameObject.layer) & playerMask.value) != 0) Entered?.Invoke(); }
    void OnTriggerExit2D(Collider2D c) { if (((1 << c.gameObject.layer) & playerMask.value) != 0) Exited?.Invoke(); }
}
