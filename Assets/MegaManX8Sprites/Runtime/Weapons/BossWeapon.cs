using System;
using UnityEngine;

/// <summary>
/// Estado em runtime de uma arma de chefe (BossWeapon.gd): munição 0..28, cooldown, desbloqueio, disparo.
/// Não é MonoBehaviour: fica na lista do WeaponSwitcher.
/// </summary>
[Serializable]
public class BossWeapon
{
    public X8WeaponData data;
    public bool active;                  // desbloqueada?
    public float currentAmmo = 28f/*0*/;
    public float maxAmmo = 28f;

    [NonSerialized] public float cooldownUntil;
    [NonSerialized] public bool lastShotWasCharged;
    [NonSerialized] public X8HudWeapon hud;

    public string Name => data ? data.weaponName : "?";
    public bool HasAmmo => currentAmmo > 0f;
    public bool CoolingDown => Time.time < cooldownUntil;

    public X8HudWeapon HudWeapon
    {
        get
        {
            if (hud == null)
                hud = new X8HudWeapon { name = Name, icon = data ? data.HudIcon : null, ammoColor = data ? data.AmmoColor : Color.white };
            hud.currentAmmo = currentAmmo;
            hud.maxAmmo = maxAmmo;
            return hud;
        }
    }

    /// <summary>Retorna a munição que sobrou acima do máximo (negativa), como increase_ammo do Godot.</summary>
    public float IncreaseAmmo(float amount)
    {
        currentAmmo += amount;
        float excess = 0f;
        if (currentAmmo > maxAmmo) { excess = maxAmmo - currentAmmo; currentAmmo = maxAmmo; }
        Sync();
        return excess;
    }

    public void ReduceAmmo(float amount)
    {
        currentAmmo = Mathf.Clamp(currentAmmo - amount, 0f, maxAmmo);
        Sync();
    }

    void Sync() { if (hud != null) { hud.currentAmmo = currentAmmo; hud.maxAmmo = maxAmmo; } }

    /// <summary>Pode começar um tiro agora? (sem cooldown e com munição, ou munição infinita).</summary>
    public bool CanStart(bool infiniteAmmo) => !CoolingDown && (infiniteAmmo || HasAmmo);

    /// <summary>fire(charge_level): consome munição, cria o projétil e inicia o cooldown. Retorna o projétil (ou null).</summary>
    public Projectile Fire(bool charged, Vector3 origin, int facing, float pixelsPerUnit, bool infiniteAmmo, AudioSource audio)
    {
        if (data == null) return null;
        Projectile prefab = charged && data.chargedShot ? data.chargedShot : data.regularShot;
        if (prefab == null) return null;

        // BossWeapon.gd: tiro carregado nasce 24 px para trás (-24*dir)
        Vector3 pos = origin;
        if (charged) pos.x -= 24f / pixelsPerUnit * facing;

        Projectile p = UnityEngine.Object.Instantiate(prefab, pos, Quaternion.identity);
        p.Launch(facing, pixelsPerUnit);

        if (!infiniteAmmo) ReduceAmmo(charged ? data.chargedAmmoCost : data.regularAmmoCost);
        lastShotWasCharged = charged;
        cooldownUntil = Time.time + data.cooldown;

        AudioClip clip = charged && data.chargedSound ? data.chargedSound : data.sound;
        if (audio && clip) audio.PlayOneShot(clip);
        return p;
    }
}
