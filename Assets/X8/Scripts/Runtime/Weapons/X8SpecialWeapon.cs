using UnityEngine;

/// <summary>
/// Base das armas especiais de armadura completa (Weapon.gd + GigaCrashWeapon.gd / XDrive.gd):
/// GigaCrash (Icarus) e XDrive (Hermes). Ficam ativas só com o conjunto completo equipado (X8PlayerArmor.FullArmor()),
/// carregam acertando inimigos (+1 por hit/kill, mín. 0,2 s entre cargas) e disparam pela tecla "select_special"
/// (Z / botão 7 no Godot) quando a barra está cheia. Também disparam se a arma for selecionada e o jogador atirar.
/// weaponName deve ser igual ao X8WeaponData.weaponName ("GigaCrash" / "XDrive").
/// Não ported: o ciclo de cores da paleta quando carregada (cosmético).
/// </summary>
public abstract class X8SpecialWeapon : X8WeaponBehavior, ISpecialWeapon
{
    [Header("Special")]
    public string requiredArmor = "icarus";                 // "icarus" ou "hermes"
    public float maxAmmo = 60f;
    public float ammoPerShot = 60f;
    public KeyCode specialKey = KeyCode.Z;
    public string specialButton = "";                       // botão do Input Manager (opcional)
    public X8PlayerArmor armor;

    BossWeapon bw;
    float ownAmmo, lastHit = -10f;
    bool active;

    // ISpecialWeapon
    public string Name => weaponName;
    public bool Active => active;
    public float CurrentAmmo => bw != null ? bw.currentAmmo : ownAmmo;
    public float MaxAmmo => maxAmmo;

    protected bool HasAmmo => CurrentAmmo >= maxAmmo;
    protected bool HasControl => Player && !Player.InputLocked && !Player.ForcedMovement && !Player.IsRiding && !GamePause.IsPaused;

    protected override void OnInit()
    {
        bw = switcher.bossWeapons.Find(b => b.data != null && b.data.weaponName == weaponName);
        if (bw != null) { bw.maxAmmo = maxAmmo; bw.active = false; }
        if (!armor) armor = Player.GetComponentInChildren<X8PlayerArmor>();
        if (!armor) armor = FindFirstObjectByType<X8PlayerArmor>();
        if (armor) { armor.Equipped += OnEquip; OnEquip(null); }
        Player.Died += OnZeroHealth;
        PlayerEvents.HitEnemy += Recharge;
        PlayerEvents.EnemyKill += RechargeObj;
    }

    void OnDestroy()
    {
        if (armor) armor.Equipped -= OnEquip;
        if (Player) Player.Died -= OnZeroHealth;
        PlayerEvents.HitEnemy -= Recharge;
        PlayerEvents.EnemyKill -= RechargeObj;
    }

    void OnEquip(string piece)
    {
        bool match = armor && armor.FullArmor() == requiredArmor;
        if (match)
        {
            active = true;
            SetAmmo(maxAmmo);
            X8HudEvents.RaiseSpecialActivated(this);
        }
        else
        {
            bool was = active;
            active = false;
            OnDeactivated();
            if (was) X8HudEvents.RaiseSpecialDeactivated(this);
            if (switcher.Current == bw && bw != null) switcher.SetBuster();
        }
        if (bw != null) bw.active = active;
        switcher.RefreshList();
    }

    protected virtual void OnDeactivated() { }
    protected virtual void OnZeroHealth() { }

    protected void SetAmmo(float v)
    {
        v = Mathf.Clamp(v, 0f, maxAmmo);
        if (bw != null)
        {
            float d = v - bw.currentAmmo;
            if (d > 0f) bw.IncreaseAmmo(d); else if (d < 0f) bw.ReduceAmmo(-d);
        }
        else ownAmmo = v;
    }

    protected virtual bool CanRecharge => active && CurrentAmmo < maxAmmo;
    void Recharge() { if (CanRecharge && Time.time > lastHit + 0.2f) { lastHit = Time.time; SetAmmo(CurrentAmmo + 1f); } }
    void RechargeObj(object o) { Recharge(); }

    protected virtual void Update()
    {
        if (!active || !Player) return;
        bool pressed = Input.GetKeyDown(specialKey) || (!string.IsNullOrEmpty(specialButton) && Input.GetButtonDown(specialButton));
        if (pressed && HasAmmo && HasControl) Activate();
    }

    public override bool TryFire(BossWeapon w, bool charged)
    {
        if (active && HasAmmo && HasControl) Activate();
        return true;                                        // nunca usa o disparo padrão
    }

    protected abstract void Activate();
}
