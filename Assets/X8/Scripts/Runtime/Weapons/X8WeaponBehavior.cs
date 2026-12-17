using UnityEngine;

/// <summary>
/// Gancho para armas com comportamento próprio (equivale aos scripts XxxWeapon.gd que estendem BossWeapon:
/// ThunderDancerWeapon, FireDash, OpticShieldWeapon, GigaCrashWeapon, XDrive...).
/// Coloque o componente no Player (ou filho) e defina 'weaponName' igual a X8WeaponData.weaponName.
/// O WeaponSwitcher chama TryFire antes do disparo padrão: devolva true se tratou o tiro (então o padrão não roda).
/// </summary>
public abstract class X8WeaponBehavior : MonoBehaviour
{
    public string weaponName;
    protected WeaponSwitcher switcher;
    protected PlayerController2D Player => switcher.Player;

    public void Init(WeaponSwitcher sw) { switcher = sw; OnInit(); }
    protected virtual void OnInit() { }

    /// <summary>Retorna true se tratou o disparo. 'charged' = tiro carregado.</summary>
    public abstract bool TryFire(BossWeapon w, bool charged);

    // ---- helpers (reduce_*_ammo + start_cooldown do BossWeapon.gd) ----
    protected void SpendAmmoAndCooldown(BossWeapon w, bool charged, float cooldownOverride = -1f)
    {
        if (!switcher.InfiniteAmmo) w.ReduceAmmo(charged ? w.data.chargedAmmoCost : w.data.regularAmmoCost);
        w.lastShotWasCharged = charged;
        w.cooldownUntil = Time.time + (cooldownOverride >= 0f ? cooldownOverride : w.data.cooldown);
    }

    protected void PlaySound(AudioClip clip) { if (clip && switcher.Audio) switcher.Audio.PlayOneShot(clip); }

    /// <summary>Instancia um projétil na posição dada e já o lança na direção do jogador.</summary>
    protected T Spawn<T>(T prefab, Vector3 pos, int facing) where T : Projectile
    {
        if (!prefab) { Debug.LogError("X8WeaponBehavior: projétil não configurado em " + weaponName, this); return null; }
        var p = Instantiate(prefab, pos, Quaternion.identity);
        p.Launch(facing, Player.pixelsPerUnit);
        return p;
    }

    protected SpriteRenderer PlayerSprite => Player.GetComponentInChildren<SpriteRenderer>();
    protected void SetPlayerAlpha(float a) { var sr = PlayerSprite; if (sr) { var c = sr.color; c.a = a; sr.color = c; } }
    protected void GrantInvulnerability(float seconds) => Player.SendMessage("GrantInvulnerability", seconds, SendMessageOptions.DontRequireReceiver);
}
