using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Porte de GigaCrashWeapon.gd (arma especial do conjunto Icarus). Gasta toda a barra (60), esconde o jogador
/// (alpha 0.01), o deixa invulnerável e parado e volta para o Buster. Ao fim restaura tudo.
/// weaponName = "GigaCrash"; o regularShot do X8WeaponData deve ser o prefab X8GigaCrashStart.
/// </summary>
public class X8GigaCrashWeapon : X8SpecialWeapon
{
    X8GigaCrashStart running;

    void Reset() { weaponName = "GigaCrash"; requiredArmor = "icarus"; maxAmmo = 60f; ammoPerShot = 60f; }

    protected override void Activate()
    {
        var w = switcher.bossWeapons.Find(b => b.data != null && b.data.weaponName == weaponName);
        var prefab = w != null ? w.data.regularShot as X8GigaCrashStart : null;
        if (!prefab) { Debug.LogError("X8GigaCrashWeapon: regularShot precisa ser o prefab X8GigaCrashStart", this); return; }
        SetAmmo(CurrentAmmo - ammoPerShot);
        running = Instantiate(prefab, Player.transform.position, Quaternion.identity);
        running.Launch(Player.Facing, Player.pixelsPerUnit);
        running.Ended += OnEnd;
        running.Run(Player);
        Player.ForceMovement();
        SetPlayerAlpha(0.01f);
        switcher.SetBuster();
    }

    protected override void Update()
    {
        base.Update();
        if (running) GrantInvulnerability(0.15f);                // add_invulnerability("GigaCrash")
    }

    void OnEnd()
    {
        if (running) running.Ended -= OnEnd;
        running = null;
        Player.StopForcedMovement();                             // weapon_stasis.EndAbility + animação "fall"
        SetPlayerAlpha(1f);
        GrantInvulnerability(0.05f);
    }

    protected override void OnZeroHealth()
    {
        if (running) running.OnDeath();
        SetPlayerAlpha(1f);
    }
}
