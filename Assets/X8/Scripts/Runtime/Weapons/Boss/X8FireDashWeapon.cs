using System;
using UnityEngine;

/// <summary>
/// Porte de FireDash.gd (a arma FireDash do jogador). Dash de 0,285 s (diagonal 0,65x; carregado 1,75x / 1,45x diagonal)
/// com velocidade 280 px/s (x1,17 reto; carregado +60). Jogador some (alpha 0.01). Carregado: invulnerável e
/// RICOCHETEIA em paredes/chão/teto (x1,1-1,2, máx 800/500 px/s, reinicia o tempo até 5x). Se a chama bate num alvo que
/// sobrevive ou é defletida: recuo (vel. x -1/4, sobe 280 px/s decaindo em 0,25 s) e cooldown zerado.
/// weaponName = "FireDash". Colisão própria via Collider2D.Cast contra 'groundMask'.
/// Não ported: animação do WeaponStasis, luz do PitchBlack, firedash_signal.
/// </summary>
public class X8FireDashWeapon : X8WeaponBehavior
{
    public Vector2 dashSpeed = new Vector2(280f, 280f);
    public LayerMask groundMask;
    public float dashDuration = 0.285f, recoilDuration = 0.25f;
    public Vector2 speedLimit = new Vector2(800f, 500f);

    const float Skin = 0.002f;
    bool executing, charged, diagonal;
    float dashTimer, recoil, sinceRicochet, hx, vy;     // vy: px/s, y para baixo
    int ricochets;
    float healthAtStart;
    X8FireDashProjectile shot;
    Collider2D pc;
    BossWeapon weapon;
    readonly RaycastHit2D[] buf = new RaycastHit2D[8];
    ContactFilter2D filter;

    void Reset() { weaponName = "FireDash"; }

    protected override void OnInit()
    {
        switcher.WeaponChanged += OnWeaponChanged;
    }

    void OnDestroy() { if (switcher) switcher.WeaponChanged -= OnWeaponChanged; }
    void OnEnable() { PlayerEvents.PlayerDeath += Interrupt; }
    void OnDisable() { PlayerEvents.PlayerDeath -= Interrupt; }
    void OnWeaponChanged(string n) { if (executing) Interrupt(); }

    public override bool TryFire(BossWeapon w, bool isCharged)
    {
        if (executing) return true;
        weapon = w;
        if (!pc) pc = Player.GetComponent<Collider2D>();
        filter = new ContactFilter2D { useLayerMask = true, layerMask = groundMask, useTriggers = false };
        SpendAmmoAndCooldown(w, isCharged);
        PlaySound(isCharged ? w.data.chargedSound : w.data.sound);
        charged = isCharged;
        Setup();
        var prefab = (isCharged ? w.data.chargedShot : w.data.regularShot) as X8FireDashProjectile;
        if (!prefab) { Debug.LogError("X8FireDashWeapon: prefab do tiro não configurado", this); Interrupt(); return true; }
        shot = Instantiate(prefab, Player.transform);
        shot.transform.localPosition = Vector3.zero;
        shot.Launch(Player.Facing, Player.pixelsPerUnit);
        shot.Finished += Recoil;
        return true;
    }

    void Setup()
    {
        executing = true;
        dashTimer = 0.01f; recoil = 0f; sinceRicochet = 0f; ricochets = 0;
        vy = 0f; diagonal = false;
        healthAtStart = Player.CurrentHealth;
        float v = Input.GetAxisRaw("Vertical");
        if (v < -0.5f) { vy = dashSpeed.y; diagonal = true; }
        else if (v > 0.5f) { vy = -dashSpeed.y; diagonal = true; }
        float h = Input.GetAxisRaw("Horizontal");
        int dir = Mathf.Abs(h) > 0.3f ? (h > 0 ? 1 : -1) : Player.Facing;
        Player.SetFacing(dir);
        float speed = dashSpeed.x + (charged ? 60f : 0f);
        hx = speed * (diagonal ? 1f : 1.17f) * dir;
        SetPlayerAlpha(0.01f);
        Player.ForceMovement();
    }

    void FixedUpdate()
    {
        if (!executing) return;
        if (GamePause.IsPaused) return;
        float dt = Time.fixedDeltaTime;
        if (Player.CurrentHealth < healthAtStart) { Interrupt(); return; }        // evento "damage"
        if (charged) GrantInvulnerability(0.1f);
        sinceRicochet += dt;

        if (dashTimer > 0f)
        {
            dashTimer += dt;
            CheckWallHit();
            Move(hx, vy, dt);
            if (shot) { shot.dashVerticalPx = vy; shot.SetVisualDirection(Player.Facing); }
            if (EndCondition()) Interrupt();
        }
        else if (recoil > 0f)
        {
            recoil += dt;
            float k = Mathf.Clamp01(recoil / recoilDuration);
            float vUp = 280f * (1f - k);                       // tween -280 -> 0 (para cima)
            Move(hx, -vUp, dt);
            if (recoil > recoilDuration) Interrupt();
        }
    }

    bool EndCondition()
    {
        if (charged) return dashTimer > dashDuration * (diagonal ? 1.45f : 1.75f);
        return dashTimer > dashDuration * (diagonal ? 0.65f : 1f);
    }

    // ------------------------------------------------------------ movimento com colisão
    void Move(float vxPx, float vyDownPx, float dt)
    {
        float ppu = Player.pixelsPerUnit;
        float dx = Allowed(new Vector2(Mathf.Sign(vxPx), 0f), Mathf.Abs(vxPx) * dt / ppu) * Mathf.Sign(vxPx);
        float dy = Allowed(new Vector2(0f, -Mathf.Sign(vyDownPx)), Mathf.Abs(vyDownPx) * dt / ppu) * -Mathf.Sign(vyDownPx);
        if (vxPx != 0f) Player.MoveX(dx * ppu);
        if (vyDownPx != 0f) Player.MoveY(dy * ppu);
    }

    float Allowed(Vector2 dir, float dist)
    {
        if (dist <= 0f) return 0f;
        int n = pc.Cast(dir, filter, buf, dist + Skin);
        float best = dist;
        for (int i = 0; i < n; i++) best = Mathf.Min(best, Mathf.Max(0f, buf[i].distance - Skin));
        return best;
    }

    bool Touching(Vector2 dir) { return pc.Cast(dir, filter, buf, 2f / Player.pixelsPerUnit) > 0; }

    void CheckWallHit()
    {
        if (!charged) return;
        float buildup = Mathf.Clamp(1f + sinceRicochet * 0.75f, 1.1f, 1.2f);
        if (Touching(Vector2.left) && hx <= 0f)
        { Player.SetFacing(1); hx = -hx * buildup; vy *= buildup; Ricochet(true); }
        else if (Touching(Vector2.right) && hx >= 0f)
        { Player.SetFacing(-1); hx = -hx * buildup; vy *= buildup; Ricochet(true); }

        if (Touching(Vector2.down) && vy > 0f) { vy = -vy * buildup; hx *= buildup; Ricochet(false); }
        else if (Touching(Vector2.up) && vy < 0f) { vy = -vy * buildup; hx *= buildup; Ricochet(false); }

        hx = Mathf.Clamp(hx, -speedLimit.x, speedLimit.x);
        vy = Mathf.Clamp(vy, -speedLimit.y, speedLimit.y);
    }

    void Ricochet(bool wall)
    {
        if (shot) shot.Explode();
        if (ricochets <= 4) dashTimer = 0.01f; else dashTimer *= 0.95f;
        ricochets++; sinceRicochet = 0f;
        if (wall) SwitchDirection();
    }

    void SwitchDirection()
    {
        float v = Input.GetAxisRaw("Vertical");
        bool down = v < -0.5f, up = v > 0.5f;
        if (down)
        {
            if (vy == 0f) { vy = Mathf.Abs(hx / 2f); diagonal = true; }
            else if (vy < 0f) { vy = 0f; diagonal = false; }
        }
        else if (up)
        {
            if (vy == 0f) { vy = -Mathf.Abs(hx / 2f); diagonal = true; }
            else if (vy > 0f) { vy = 0f; diagonal = false; }
        }
    }

    // ------------------------------------------------------------ recuo / fim
    void Recoil()
    {
        if (!executing || recoil > 0f) return;
        SetPlayerAlpha(1f);
        if (shot) shot.Finish();
        hx = -hx / 4f;
        dashTimer = 0f;
        recoil = 0.01f;
        if (shot) shot.Explode();
        if (weapon != null) weapon.cooldownUntil = Time.time;             // cooldown cancelado
    }

    /// <summary>interrupt()/end(): termina o dash. Pode ser chamado de fora (ex.: outra habilidade forçada).</summary>
    public void Interrupt()
    {
        if (!executing) return;
        executing = false;
        SetPlayerAlpha(1f);
        if (shot) { shot.Finished -= Recoil; shot.Finish(); }
        dashTimer = 0f; recoil = 0f;
        Player.StopForcedMovement();
        Player.SendMessage("StartDashFall", SendMessageOptions.DontRequireReceiver);    // start_dashfall (opcional)
        GrantInvulnerability(0.25f);
    }
}
