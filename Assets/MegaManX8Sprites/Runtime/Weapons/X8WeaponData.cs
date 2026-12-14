using UnityEngine;

/// <summary>
/// Equivalente ao WeaponResource.gd. Um asset por arma de chefe.
/// Menu: Assets > Create > X8 > Weapon Data, ou use Tools > X8 > Criar armas dos chefes (gera as 8 + GigaCrash/XDrive).
/// </summary>
[CreateAssetMenu(menuName = "X8/Weapon Data", fileName = "NewWeapon")]
public class X8WeaponData : ScriptableObject
{
    public string weaponName = "Weapon";        // short_name / nome exibido. "Buster" no nome = é o Buster
    public string collectible = "";             // ex.: panda_weapon (usado por Unlock)
    public Texture2D iconTexture;               // selectable_weapon_0N.png (16x16): o HUD recorta o 10x10 sozinho
    public Sprite icon;                         // opcional: sprite 10x10 já pronto (tem prioridade)
    public Texture2D fadedIconTexture;          // faded_weapon_0N.png (menu de pausa; não usado ainda)

    Sprite cropped;
    /// <summary>Ícone 10x10 para o HUD.</summary>
    public Sprite HudIcon
    {
        get
        {
            if (icon) return icon;
            if (!cropped && iconTexture) cropped = X8Hud.CropWeaponIcon(iconTexture);
            return cropped;
        }
    }

    [Header("Tiro")]
    public Projectile regularShot;
    public Projectile chargedShot;
    public float regularAmmoCost = 1f;
    public float chargedAmmoCost = 4f;
    public float cooldown = 0.1f;

    [Header("Som")]
    public AudioClip sound;
    public AudioClip chargedSound;

    [Header("Paleta (MainColor1..6 do .tres)")]
    public Color[] colors = new Color[6];       // aplicada em R_MainColor1..6
    public Color ChargeColor => colors != null && colors.Length > 1 ? colors[1] : Color.white;   // get_charge_color = MainColor2
    public Color AmmoColor => colors != null && colors.Length > 0 ? colors[0] : Color.white;
}
