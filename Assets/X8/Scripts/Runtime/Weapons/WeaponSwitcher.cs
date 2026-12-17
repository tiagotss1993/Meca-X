using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// PrimaryShot.gd + WeaponChanger.gd: troca de poder (L/R com wrap, atalho para o Buster), munição, desbloqueio e disparo.
/// Coloque no player. Adicione as armas (BossWeapon.data = X8WeaponData) em "bossWeapons" NA ORDEM do Godot:
/// OpticShield, SqueezeBomb, DarkArrow, ThunderDancer, BlastLauncher, CrystalBouncer, DriftDiamond, FireDash, GigaCrash, XDrive.
/// O Buster é a posição 0 e continua sendo atirado pelo PlayerController2D.
/// </summary>
[RequireComponent(typeof(PlayerController2D))]
public class WeaponSwitcher : MonoBehaviour, IShotOverride
{
    [Header("Armas")]
    public List<BossWeapon> bossWeapons = new List<BossWeapon>();
    public Sprite busterIcon;                              // opcional (ícone 10x10 do Buster no HUD)
    public Color busterAmmoColor = Color.white;
    public bool infiniteAmmo;                              // debug
    [Tooltip("Nível de carga (0..3 do PlayerController2D) a partir do qual o tiro é o carregado. Godot: charge_level >= 3.")]
    public int chargedLevel = 2;

    [Header("Input (teclas; deixe o nome do botão vazio para ignorar)")]
    public KeyCode leftKey = KeyCode.Q;
    public KeyCode rightKey = KeyCode.E;
    public KeyCode resetKey = KeyCode.R;
    public string leftButton = "";                         // nome no Input Manager, ex.: "WeaponLeft"
    public string rightButton = "";
    public string resetButton = "";
    public bool inputEnabled = true;                       // WeaponChanger.active

    [Header("Extras")]
    public AudioSource audioSource;
    public AudioClip switchSound;                          // opcional
    public AudioClip ammoPickupSound;                      // charge do Godot
    public X8PaletteRecolor recolor;
    public bool persistUnlocks;                            // PlayerPrefs "x8_weapon_<collectible>"
    public bool pauseAware = true;

    public event Action<string> WeaponChanged;             // nome da arma atual
    public event Action<BossWeapon> Unlocked;

    PlayerController2D player;
    readonly Dictionary<string, X8WeaponBehavior> behaviors = new Dictionary<string, X8WeaponBehavior>();
    public PlayerController2D Player => player;
    public AudioSource Audio => audioSource;
    public bool InfiniteAmmo => infiniteAmmo;
    readonly List<BossWeapon> list = new List<BossWeapon>();   // ativas; índice 0 = Buster (null)
    int index;                                                  // 0 = Buster
    X8HudWeapon busterHud;

    public BossWeapon Current => index > 0 && index - 1 < list.Count ? list[index - 1] : null;
    public bool IsBuster => Current == null;
    public int Index => index;
    public int Count => list.Count + 1;

    // IShotOverride
    public bool OverrideActive => Current != null;

    void Awake()
    {
        player = GetComponent<PlayerController2D>();
        if (!recolor) recolor = GetComponent<X8PaletteRecolor>();
        if (!audioSource) audioSource = GetComponent<AudioSource>();
        player.shotOverride = this;
        foreach (var b in GetComponentsInChildren<X8WeaponBehavior>(true)) { b.Init(this); behaviors[b.weaponName] = b; }
        if (persistUnlocks)
            foreach (var w in bossWeapons)
                if (w.data && !string.IsNullOrEmpty(w.data.collectible) && PlayerPrefs.GetInt("x8_weapon_" + w.data.collectible, 0) == 1) w.active = true;
        foreach (var w in bossWeapons) { if (w.maxAmmo <= 0f) w.maxAmmo = 28f; }
        RefreshList();
    }

    void Start() { SetBuster(); }

    void Update()
    {
        if (pauseAware && GamePause.IsPaused) return;
        if (!inputEnabled) return;

        bool l = Pressed(leftKey, leftButton), r = Pressed(rightKey, rightButton), reset = Pressed(resetKey, resetButton);
        if (reset || (l && r)) { SetBuster(); return; }          // Godot: os dois botões = Buster
        if (l) ChangeLeft();
        else if (r) ChangeRight();
    }

    static bool Pressed(KeyCode k, string button)
    {
        if (k != KeyCode.None && Input.GetKeyDown(k)) return true;
        if (!string.IsNullOrEmpty(button)) { try { return Input.GetButtonDown(button); } catch (ArgumentException) { } }
        return false;
    }

    // ------------------------------------------------------------------ lista / troca
    /// <summary>update_list_of_weapons: Buster + armas ativas.</summary>
    public void RefreshList()
    {
        BossWeapon cur = Current;
        list.Clear();
        foreach (var w in bossWeapons) if (w.active && w.data != null) list.Add(w);
        index = cur != null && list.Contains(cur) ? list.IndexOf(cur) + 1 : 0;
    }

    public void ChangeLeft() { index = (index - 1 + Count) % Count; ApplyCurrent(); }
    public void ChangeRight() { index = (index + 1) % Count; ApplyCurrent(); }
    public void SetBuster() { index = 0; ApplyCurrent(); }

    /// <summary>select_weapon: seleciona direto por nome (short_name) ou collectible.</summary>
    public bool Select(string nameOrCollectible)
    {
        for (int i = 0; i < list.Count; i++)
        {
            var d = list[i].data;
            if (d.weaponName == nameOrCollectible || d.collectible == nameOrCollectible) { index = i + 1; ApplyCurrent(); return true; }
        }
        return false;
    }

    void ApplyCurrent()
    {
        var w = Current;
        if (recolor)
        {
            if (w == null) { recolor.ResetPalette(); recolor.SetChargeColor(Color.white); }
            else { recolor.SetPalette(w.data.colors, true); recolor.SetChargeColor(w.data.ChargeColor); }
        }
        if (switchSound && audioSource) audioSource.PlayOneShot(switchSound);
        X8HudEvents.RaiseChangedWeapon(CurrentHud());
        WeaponChanged?.Invoke(w != null ? w.Name : "Buster");
    }

    /// <summary>O Buster não mostra barra de munição: o HUD recebe null e esconde a barra.</summary>
    X8HudWeapon CurrentHud()
    {
        var w = Current;
        if (w == null) return null;
        return w.HudWeapon;
    }

    // ------------------------------------------------------------------ desbloqueio / munição
    /// <summary>unlock_weapon(collectible): chame quando o jogador pegar o item do chefe (ex.: "panda_weapon").</summary>
    public bool Unlock(string collectible)
    {
        foreach (var w in bossWeapons)
        {
            if (w.data == null || w.data.collectible != collectible) continue;
            w.active = true;
            w.currentAmmo = w.maxAmmo;
            if (persistUnlocks) { PlayerPrefs.SetInt("x8_weapon_" + collectible, 1); PlayerPrefs.Save(); }
            RefreshList();
            Unlocked?.Invoke(w);
            return true;
        }
        return false;
    }

    public bool IsUnlocked(string collectible)
    {
        foreach (var w in bossWeapons) if (w.data && w.data.collectible == collectible) return w.active;
        return false;
    }

    /// <summary>add_to_ammo_reserve: a munição vai para a arma ativa com MENOS munição (abaixo de 28). Retorna true se alguém recebeu.</summary>
    public bool AddAmmoReserve(float amount)
    {
        BossWeapon lowest = null;
        foreach (var w in list) if (w.currentAmmo < w.maxAmmo && (lowest == null || w.currentAmmo < lowest.currentAmmo)) lowest = w;
        if (lowest == null) return false;
        float excess = lowest.IncreaseAmmo(amount);
        if (excess < 0f)   // sobrou: passa o resto para a próxima mais vazia
        {
            AddAmmoReserve(-excess);
        }
        if (Current != lowest && ammoPickupSound && audioSource) audioSource.PlayOneShot(ammoPickupSound);
        return true;
    }

    public void RefillAll() { foreach (var w in bossWeapons) w.currentAmmo = w.maxAmmo; }

    // ------------------------------------------------------------------ disparo (chamado pelo PlayerController2D)
    public bool OnFireDown()
    {
        var w = Current;
        if (w == null || !w.CanStart(infiniteAmmo)) return false;
        return Shoot(w, false);
    }

    public bool OnFireRelease(int chargeLevel)
    {
        var w = Current;
        if (w == null || chargeLevel < chargedLevel || !w.CanStart(infiniteAmmo)) return false;
        return Shoot(w, true);
    }

    bool Shoot(BossWeapon w, bool charged)
    {
        if (behaviors.TryGetValue(w.Name, out var behavior) && behavior.TryFire(w, charged)) return true;   // comportamento especial da arma
        Projectile p = w.Fire(charged, player.ShotOrigin, player.Facing, player.pixelsPerUnit, infiniteAmmo, audioSource);
        if (p == null) return false;
        player.NotifyShot(p, charged ? chargedLevel : 0);
        return true;
    }
}
