using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Porte de DriftShoryukenDiamondWeapon.gd (a arma DriftDiamond do jogador): tiro normal = 5 espinhos em leque;
/// carregado = Shoryuken: jogador some (alpha 0.01), fica invulnerável e sobe/avança por 0,4 s
/// (horizontal 280 px/s -> 0 com EASE_OUT cúbico; vertical 340 px/s p/ cima -> 0 com EASE_IN cúbico). Termina sozinho,
/// ao morrer, ao tomar dano, ou por Interrupt() (use quando uma habilidade "Forced" começar).
/// Não ported: animação "jump" do WeaponStasis (a arma de estase fica para depois).
/// </summary>
public class X8DriftDiamondWeapon : X8MultiShotWeapon
{
    public float duration = 0.4f;
    public float horizontalSpeed = 280f, verticalSpeed = 340f;
    public float postInvulnerability = 0.25f;
    bool executing;
    X8DriftShoryuken shoryuken;
    Coroutine routine;

    void Reset() { weaponName = "DriftDiamond"; numberOfShots = 5; speed = 520f; step = 140f; }

    void OnEnable() { PlayerEvents.PlayerDeath += Finish; }
    void OnDisable() { PlayerEvents.PlayerDeath -= Finish; }

    public override bool TryFire(BossWeapon w, bool charged)
    {
        if (executing) return true;
        return base.TryFire(w, charged);
    }

    protected override void FireCharged(BossWeapon w)
    {
        SpendAmmoAndCooldown(w, true);
        PlaySound(w.data.chargedSound);
        float inp = Input.GetAxisRaw("Horizontal");
        if (Mathf.Abs(inp) > 0.3f) Player.SetFacing(inp > 0 ? 1 : -1);
        int dir = Player.Facing;
        shoryuken = Spawn(w.data.chargedShot as X8DriftShoryuken, Player.transform.position, dir);
        executing = true;
        GrantInvulnerability(duration + postInvulnerability);
        SetPlayerAlpha(0.01f);
        if (routine != null) StopCoroutine(routine);
        routine = StartCoroutine(Run(dir));
    }

    IEnumerator Run(int dir)
    {
        Player.ForceMovement();
        float hp = Player.CurrentHealth;
        for (float t = 0f; t < duration && executing; t += Time.fixedDeltaTime)
        {
            if (Player.CurrentHealth < hp) break;                 // evento "damage"
            if (!GamePause.IsPaused)
            {
                float k = Mathf.Clamp01(t / duration);
                float vx = horizontalSpeed * dir * Mathf.Pow(1f - k, 3f);       // ease-out cúbico
                float vy = verticalSpeed * (1f - k * k * k);                      // ease-in cúbico (p/ cima)
                Player.MoveX(vx * Time.fixedDeltaTime);
                Player.MoveY(vy * Time.fixedDeltaTime);
            }
            yield return new WaitForFixedUpdate();
        }
        Finish();
    }

    /// <summary>Equivale a _on_Forced_ability_start: outra habilidade forçada interrompe o golpe.</summary>
    public void Interrupt() { Finish(); }

    void Finish()
    {
        if (!executing) return;
        executing = false;
        if (routine != null) { StopCoroutine(routine); routine = null; }
        if (shoryuken) shoryuken.Finish();
        Player.StopForcedMovement();
        SetPlayerAlpha(1f);
        GrantInvulnerability(postInvulnerability);
    }
}
