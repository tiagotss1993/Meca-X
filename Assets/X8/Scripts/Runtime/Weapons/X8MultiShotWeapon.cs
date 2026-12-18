using UnityEngine;

/// <summary>
/// Porte de MultiShotWeapon.gd (BossWeapon que atira 'numberOfShots' projéteis em leque).
/// Godot: launch = ((speed - |step*n|) * dir, step*n), n de -floor(N/2) até +; sprite gira launch.y/330 (invertido se olhando p/ esquerda).
/// No Player.tscn: CrystalBouncer = 3 tiros, speed 420, step 120. DriftDiamond = 5, 520, 140 (padrão).
/// Coloque no Player e defina weaponName igual ao X8WeaponData.weaponName.
/// </summary>
public class X8MultiShotWeapon : X8WeaponBehavior
{
    public int numberOfShots = 5;
    public float speed = 520f;
    public float step = 140f;

    public override bool TryFire(BossWeapon w, bool charged)
    {
        if (charged) FireCharged(w); else FireRegular(w);
        return true;
    }

    protected virtual void FireRegular(BossWeapon w)
    {
        SpendAmmoAndCooldown(w, false);
        PlaySound(w.data.sound);
        int dir = Player.Facing;
        Vector3 pos = Player.ShotOrigin;
        int n = -(numberOfShots / 2);
        for (int i = 0; i < numberOfShots; i++, n++)
        {
            var shot = w.data.regularShot as X8MultiShotProjectile;
            if (!shot) { Debug.LogError("X8MultiShotWeapon: regularShot precisa ser um X8MultiShotProjectile (" + weaponName + ")", this); return; }
            var inst = Instantiate(shot, pos, Quaternion.identity);
            inst.launchVelocityPx = new Vector2((speed - Mathf.Abs(step * n)) * dir, step * n);
            inst.visualRotationRad = (dir > 0 ? inst.launchVelocityPx.y : -inst.launchVelocityPx.y) / 330f;
            inst.Launch(dir, Player.pixelsPerUnit);
        }
    }

    protected virtual void FireCharged(BossWeapon w)
    {
        SpendAmmoAndCooldown(w, true);
        PlaySound(w.data.chargedSound);
        Spawn(w.data.chargedShot, Player.ShotOrigin, Player.Facing);
    }
}
