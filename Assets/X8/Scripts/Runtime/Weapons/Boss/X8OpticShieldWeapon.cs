using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Porte de OpticShieldWeapon.gd (a arma OpticShield do jogador): tiro normal = escudo (substitui o anterior, custo + cooldown);
/// carregado = raio vertical X8OpticShieldCharged na posição do tiro (sem cooldown). weaponName = "OpticShield".
/// Não ported: OpticRadar.gd (sem uso no jogo original).
/// </summary>
public class X8OpticShieldWeapon : X8WeaponBehavior
{
    X8OpticShieldBubble current;
    void Reset() { weaponName = "OpticShield"; }

    public override bool TryFire(BossWeapon w, bool charged)
    {
        if (charged)
        {
            SpendAmmoAndCooldown(w, true, 0f);
            Spawn(w.data.chargedShot as X8OpticShieldCharged, Player.ShotOrigin, Player.Facing);
            return true;
        }
        SpendAmmoAndCooldown(w, false);
        PlaySound(w.data.sound);
        if (current) current.Expire();
        var prefab = w.data.regularShot as X8OpticShieldBubble;
        if (!prefab) { Debug.LogError("X8OpticShieldWeapon: regularShot precisa ser o prefab do escudo (X8OpticShieldBubble)", this); return true; }
        current = Instantiate(prefab, Player.transform.position, Quaternion.identity);
        current.Init(Player, Player.pixelsPerUnit);
        return true;
    }
}
