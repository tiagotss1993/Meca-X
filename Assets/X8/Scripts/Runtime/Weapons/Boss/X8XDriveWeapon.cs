using UnityEngine;

/// <summary>
/// Porte de XDrive.gd (arma especial do conjunto Hermes). Ao ativar (barra cheia): invulnerabilidade total,
/// cura tudo que for "curável" (evento xdrive -> X8LifeSteal), volta ao Buster e a barra DRENA 5/s (12 s com 60).
/// Acaba quando a barra zera, ao morrer ou por RemoveBuff() (chame ao entrar numa cápsula). Durante o buff a barra
/// não recarrega. weaponName = "XDrive", requiredArmor "hermes".
/// Campos opcionais: sons/partículas/flash/trail do prefab do Player.
/// </summary>
public class X8XDriveWeapon : X8SpecialWeapon
{
    public AudioSource activateSound;
    public ParticleSystem particles;
    public GameObject flash;                       // sprite do flash inicial (liga e desliga)
    public GameObject trail;                       // rastro enquanto buffado
    public float drainPerSecond = 5f;
    public bool Buffed { get; private set; }

    void Reset() { weaponName = "XDrive"; requiredArmor = "hermes"; maxAmmo = 60f; ammoPerShot = 0f; }

    protected override bool CanRecharge => !Buffed && base.CanRecharge;

    protected override void Activate()
    {
        if (Buffed) return;
        Buffed = true;
        if (activateSound) activateSound.Play();
        if (flash) { flash.SetActive(true); Invoke(nameof(HideFlash), 0.4f); }
        if (particles) particles.Play();
        if (trail) trail.SetActive(true);
        PlayerEvents.RaiseXDrive();
        X8GameEvents.EmitXDrive();
        switcher.SetBuster();
    }

    void HideFlash() { if (flash) flash.SetActive(false); }

    void FixedUpdate()
    {
        if (!Buffed) return;
        GrantInvulnerability(0.1f);                                   // add_invulnerability("xdrive")
        if (HasControl) SetAmmo(CurrentAmmo - drainPerSecond * Time.fixedDeltaTime);
        if (CurrentAmmo <= 0f) RemoveBuff();
    }

    /// <summary>remove_buff(): também ligado a "capsule_entered".</summary>
    public void RemoveBuff()
    {
        if (!Buffed) return;
        Buffed = false;
        GrantInvulnerability(0.05f);
        if (trail) trail.SetActive(false);
        if (particles) particles.Stop();
    }

    protected override void OnDeactivated() { RemoveBuff(); }
    protected override void OnZeroHealth() { if (trail) trail.SetActive(false); RemoveBuff(); }
}
