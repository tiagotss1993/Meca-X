using System.Collections;
using UnityEngine;

/// <summary>
/// Porte de ThunderDancer.gd: raio instantâneo. 1 quadro depois de nascer procura o inimigo mais próximo (tracker),
/// desenha o raio (LineRenderer) até o ponto mais próximo do collider dele e cria o "impacto" (X8ThunderDancerStrike).
/// Dura 0,25 s. Lâmpadas ("Lamp") recebem SendMessage("Energize").
/// </summary>
public class X8ThunderDancer : X8PlayerProjectile
{
    [Header("Thunder Dancer")]
    public X8TargetTracker tracker;
    public LineRenderer line;
    public Texture[] lineTextures;
    public X8ThunderDancerStrike strikePrefab;          // collision_projectile
    public float duration = 0.25f;

    protected override void Awake() { base.Awake(); if (!tracker) tracker = GetComponentInChildren<X8TargetTracker>(); if (!line) line = GetComponentInChildren<LineRenderer>(); }

    protected override void OnSetup()
    {
        if (tracker) { var s = tracker.transform.localScale; s.x = Mathf.Abs(s.x) * direction; tracker.transform.localScale = s; }
        if (line)
        {
            if (lineTextures != null && lineTextures.Length > 0) line.material.mainTexture = lineTextures[Random.Range(0, lineTextures.Length)];
            line.enabled = false; line.useWorldSpace = true;
        }
    }

    protected override void OnUpdate(float dt)
    {
        if (timer > 0.017f && !ending)
        {
            var target = tracker ? tracker.GetClosestTarget() : null;
            if (target)
            {
                Vector2 end = ClosestPointOn(target) + Random.insideUnitCircle * (2f / ppu);
                if (line) { line.enabled = true; line.positionCount = 2; line.SetPosition(0, transform.position); line.SetPosition(1, end); StartCoroutine(FadeLine()); }
                if (strikePrefab)
                {
                    var st = Instantiate(strikePrefab, end, Quaternion.identity, transform);
                    st.Launch(direction, ppu);
                }
                if (target.name.Contains("Lamp")) target.SendMessage("Energize", SendMessageOptions.DontRequireReceiver);
            }
            ending = true;
        }
        if (ending && timer > duration) DestroyProjectile();
    }

    Vector2 ClosestPointOn(Transform target)
    {
        var col = target.GetComponentInParent<Collider2D>() ?? target.GetComponentInChildren<Collider2D>();
        return col ? col.ClosestPoint(transform.position) : (Vector2)target.position;
    }

    IEnumerator FadeLine()
    {
        Color a = new Color(2f, 2f, 2f, 1f), b = new Color(0f, 0.75f, 0.75f, 0.5f), c = new Color(0f, 0f, 0f, 0f);
        float h = duration / 2f;
        for (float t = 0; t < h; t += Time.deltaTime) { SetLine(Color.Lerp(a, b, t / h)); yield return null; }
        for (float t = 0; t < h; t += Time.deltaTime) { SetLine(Color.Lerp(b, c, t / h)); yield return null; }
        SetLine(c);
    }
    void SetLine(Color col) { if (line) { line.startColor = col; line.endColor = col; } }

    protected override void OnHit(float hp) { }          // o raio não some ao acertar
}

/// <summary>
/// Porte de ThunderDancerCharged.gd (o "impacto"): toca "flash" e depois a animação do raio; o dano só existe entre
/// os quadros 3 e 4 de ~12. Animator: estado "strike" com 'frameCount' quadros (padrão 13); o flash é opcional.
/// </summary>
public class X8ThunderDancerStrike : X8PlayerProjectile
{
    public int frameCount = 13;
    public string strikeState = "strike";
    bool damageOn;

    protected override void Awake() { base.Awake(); DisableDamage(); }

    protected override void OnSetup()
    {
        if (anim) anim.Play(strikeState, 0, 0f);
        if (rend) { rend.enabled = true; rend.flipX = Random.value < 0.25f; rend.flipY = Random.value is >= 0.25f and < 0.5f; }
    }

    int Frame => anim ? Mathf.FloorToInt(anim.GetCurrentAnimatorStateInfo(0).normalizedTime * frameCount) : 0;

    protected override void OnUpdate(float dt)
    {
        int f = Frame;
        if (f > 11) { DestroyProjectile(); return; }
        if (f > 2 && !damageOn && f <= 4) { EnableDamage(); damageOn = true; }
        else if (f > 4 && damageOn) { DisableDamage(); damageOn = false; }
    }

    protected override void OnHit(float hp) { }
    protected override void OnDeflect() { }
    protected override void OnScreenExit() { }
}

/// <summary>Porte de ThunderDancerEnd.gd: rastro/clarão do dash carregado (visual + dano ligados desde o início).</summary>
public class X8ThunderDancerEnd : X8PlayerProjectile
{
    protected override void OnSetup() { EnableVisuals(); EnableDamage(); if (anim) anim.Play(0, 0, 0f); }
    protected override void OnHit(float hp) { }
    protected override void OnDeflect() { if (anim) anim.speed = 2f; }
}

/// <summary>
/// Porte de ThunderDancerWeapon.gd: o tiro carregado vira um DASH de raio (0,12 s a 800 px/s) — o X fica invisível e
/// invulnerável e deixa o clarão (chargedShot) no ponto de partida. Dá 3 cargas por 1 s: apertar tiro de novo dá outro dash.
/// </summary>
public class X8ThunderDancerWeapon : X8WeaponBehavior
{
    public float horizontalSpeed = 800f;          // px/s
    public float dashDuration = 0.12f;
    public float abilityDuration = 1f;
    public float postInvulnerability = 0.25f;
    int chargesLeft;
    float chargesExpireAt;
    bool dashing;
    Coroutine routine;

    void Reset() { weaponName = "ThunderDancer"; }

    public override bool TryFire(BossWeapon w, bool charged)
    {
        if (dashing) return true;
        if (chargesLeft > 0 && Time.time < chargesExpireAt)
        {
            Dash(w);
            return true;
        }
        if (!charged) return false;                       // tiro normal: comportamento padrão
        SpendAmmoAndCooldown(w, true);
        chargesLeft = 3; chargesExpireAt = Time.time + abilityDuration;
        Dash(w);
        return true;
    }

    void Dash(BossWeapon w)
    {
        chargesLeft = Mathf.Clamp(chargesLeft - 1, 0, 2);
        float dirInput = Input.GetAxisRaw("Horizontal");
        if (Mathf.Abs(dirInput) > 0.3f) Player.SetFacing(dirInput > 0 ? 1 : -1);
        PlaySound(w.data.chargedSound);
        int facing = Player.Facing;
        if (w.data.chargedShot) Spawn(w.data.chargedShot, Player.transform.position, facing);
        if (routine != null) StopCoroutine(routine);
        routine = StartCoroutine(DashRoutine(facing));
    }

    IEnumerator DashRoutine(int facing)
    {
        dashing = true;
        SetPlayerAlpha(0.01f);
        GrantInvulnerability(dashDuration + postInvulnerability);
        Player.ForceMovement();
        for (float t = 0; t < dashDuration; t += Time.fixedDeltaTime)
        {
            if (!GamePause.IsPaused) Player.MoveX(horizontalSpeed * Time.fixedDeltaTime * facing);   // MoveX é em pixels
            yield return new WaitForFixedUpdate();
        }
        Player.StopForcedMovement();
        SetPlayerAlpha(1f);
        dashing = false;
    }
}
