using System.Collections;
using UnityEngine;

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
