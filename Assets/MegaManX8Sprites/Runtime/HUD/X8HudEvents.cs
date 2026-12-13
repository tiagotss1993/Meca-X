using System;
using UnityEngine;

/// <summary>Equivalente ao singleton "Event" do Godot, só com os sinais que o HUD usa.</summary>
public static class X8HudEvents
{
    public static event Action<IBossHealth> BossHealthAppear;     // boss_health_appear
    public static event Action BossHealthHide;                    // boss_health_hide
    public static event Action<X8Hud.BossBarStyle> SetBossBar;    // set_boss_bar
    public static event Action<float> HealableAmount;             // healable_amount
    public static event Action DisabledLifesteal;                 // disabled_lifesteal
    public static event Action FadeOut;                           // fade_out
    public static event Action FinalFadeOut;                      // final_fade_out (termina em branco)
    public static event Action<bool> NewCameraFocus;              // new_camera_focus (true = montaria)
    public static event Action RidearmorActivate;                 // ridearmor_activate
    public static event Action RidearmorDeactivate;               // ridearmor_deactivate
    public static event Action StageStart;                        // stage_start  -> mostra READY
    public static event Action ShowWarning;                       // show_warning -> mostra WARNING
    public static event Action<X8HudWeapon> ChangedWeapon;        // changed_weapon
    public static event Action<ISpecialWeapon> SpecialActivated;  // special_activated
    public static event Action<ISpecialWeapon> SpecialDeactivated;// special_deactivated
    public static event Action Collected;                         // collected (peça de armadura)

    public static void RaiseBossHealthAppear(IBossHealth b) => BossHealthAppear?.Invoke(b);
    public static void RaiseBossHealthHide() => BossHealthHide?.Invoke();
    public static void RaiseSetBossBar(X8Hud.BossBarStyle s) => SetBossBar?.Invoke(s);
    public static void RaiseHealableAmount(float v) => HealableAmount?.Invoke(v);
    public static void RaiseDisabledLifesteal() => DisabledLifesteal?.Invoke();
    public static void RaiseFadeOut() => FadeOut?.Invoke();
    public static void RaiseFinalFadeOut() => FinalFadeOut?.Invoke();
    public static void RaiseNewCameraFocus(bool onRide) => NewCameraFocus?.Invoke(onRide);
    public static void RaiseRidearmorActivate() => RidearmorActivate?.Invoke();
    public static void RaiseRidearmorDeactivate() => RidearmorDeactivate?.Invoke();
    public static void RaiseStageStart() => StageStart?.Invoke();
    public static void RaiseShowWarning() => ShowWarning?.Invoke();
    public static void RaiseChangedWeapon(X8HudWeapon w) => ChangedWeapon?.Invoke(w);
    public static void RaiseSpecialActivated(ISpecialWeapon w) => SpecialActivated?.Invoke(w);
    public static void RaiseSpecialDeactivated(ISpecialWeapon w) => SpecialDeactivated?.Invoke(w);
    public static void RaiseCollected() => Collected?.Invoke();
}

/// <summary>Qualquer chefe que queira aparecer na barra de vida.</summary>
public interface IBossHealth
{
    float CurrentHealth { get; }
    float MaxHealth { get; }
    event Action<float> Damaged;      // dispara o "blink" da barra (took_damage)
}

/// <summary>Arma selecionada para exibir na barra de munição (WeaponBar.gd). Buster => não mostra barra.</summary>
public class X8HudWeapon
{
    public string name;
    public Sprite icon;               // ícone 10x10 (ver X8Hud.CropWeaponIcon para cortar o de 16x16)
    public Color ammoColor = Color.white;   // substitui o palette-swap do shader
    public float currentAmmo;
    public float maxAmmo = 28f;
    public bool IsBuster => name != null && name.Contains("Buster");
}

/// <summary>XDrive (hermes) e outros especiais mostrados na SpecialBar.</summary>
public interface ISpecialWeapon
{
    string Name { get; }              // "XDrive" => hermes, qualquer outro => icarus
    bool Active { get; }
    float CurrentAmmo { get; }
    float MaxAmmo { get; }
}
