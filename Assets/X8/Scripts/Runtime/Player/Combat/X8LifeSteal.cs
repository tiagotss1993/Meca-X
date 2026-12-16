using UnityEngine;

/// <summary>
/// LifeSteal.gd (corpo Hermes). Depois de levar dano você ganha uma quantidade "curável" igual ao dano; acertar inimigos
/// devolve 1 de vida por vez (no mínimo 0.33 s entre curas). A quantidade decai: -1 após 1.5 s e depois -1 a cada 0.65 s.
/// Começa DESATIVADO: o equip do corpo Hermes chama Activate(); o corpo Icarus chama Deactivate().
/// Fontes de cura: PlayerEvents.HitEnemy / EnemyKill. PlayerEvents.XDrive cura tudo de uma vez.
/// Pickups de vida (PlayerEvents.CollectedHealth) e Sub Tank (X8Subtanks.HealthRestored) removem a quantidade curável.
/// </summary>
public class X8LifeSteal : MonoBehaviour
{
    public PlayerController2D player;
    public X8PaletteRecolor recolor;                     // opcional: flash ao curar
    public bool active = false;
    public float firstDecay = 1.5f;
    public float lifestealDecay = 0.65f;
    public float minimumTimeBetweenHeals = 0.33f;
    public AudioClip healClip;                           // som "heal_sound" (-6 dB, pitch 0.95)
    [Range(0f, 1f)] public float volume = 0.5f;

    int healable;
    float timer, lastTimeHit, lastTimeDecay;
    bool executing, firstDecayed;
    AudioSource src;

    public int HealableAmount => healable;

    void Awake()
    {
        if (!player) player = GetComponent<PlayerController2D>();
        if (!recolor) recolor = GetComponent<X8PaletteRecolor>();
        src = gameObject.AddComponent<AudioSource>();
        src.playOnAwake = false; src.pitch = 0.95f;
    }

    void OnEnable()
    {
        if (player) { player.Damaged += OnDamaged; player.Died += Deactivate; }
        PlayerEvents.HitEnemy += OnHitEnemy;
        PlayerEvents.EnemyKill += OnKill;
        PlayerEvents.XDrive += HealAllAtOnce;
        PlayerEvents.CollectedHealth += OnCollected;
        X8Subtanks.HealthRestored += OnSubtankHeal;
    }

    void OnDisable()
    {
        if (player) { player.Damaged -= OnDamaged; player.Died -= Deactivate; }
        PlayerEvents.HitEnemy -= OnHitEnemy;
        PlayerEvents.EnemyKill -= OnKill;
        PlayerEvents.XDrive -= HealAllAtOnce;
        PlayerEvents.CollectedHealth -= OnCollected;
        X8Subtanks.HealthRestored -= OnSubtankHeal;
    }

    public void Activate() { active = true; }

    public void Deactivate()
    {
        active = false; executing = false; healable = 0;
        X8HudEvents.RaiseDisabledLifesteal();
    }

    void OnDamaged(float reducedHealth)                  // reduced_health(param)
    {
        if (!active) return;
        Adjust(Mathf.RoundToInt(reducedHealth));
        if (!executing) Begin();
    }

    void Begin()                                         // _Setup
    {
        executing = true; timer = 0f; lastTimeHit = 0f; lastTimeDecay = 0f; firstDecayed = false;
    }

    void Update()
    {
        if (!executing) return;
        timer += Time.deltaTime;
        healable = Mathf.Clamp(healable, 0, Mathf.Max(0, Mathf.RoundToInt(player.maxHealth - player.CurrentHealth)));
        if (!firstDecayed)
        {
            if (timer > firstDecay) { Decay(); firstDecayed = true; }
        }
        else if (timer > lastTimeDecay + lifestealDecay) Decay();

        if (healable <= 0 || player.CurrentHealth <= 0f) executing = false;     // _EndCondition
    }

    void Decay() { Adjust(-1); lastTimeDecay = timer; }

    void Adjust(int amount)
    {
        healable += amount;
        X8HudEvents.RaiseHealableAmount(healable);
    }

    void Heal(int amount = 1)
    {
        amount = Mathf.Clamp(amount, 0, healable);
        if (amount <= 0) return;
        player.Heal(amount);
        RemoveHealable(amount);
        if (healClip) { src.Stop(); src.PlayOneShot(healClip, volume); }
        if (recolor) recolor.Flash(0.05f);
        lastTimeHit = timer;
    }

    void RemoveHealable(int amount)
    {
        if (!executing) return;
        healable = Mathf.Clamp(healable - amount, 0, 16);
        X8HudEvents.RaiseHealableAmount(healable);
    }

    void OnHitEnemy() { if (executing && timer > lastTimeHit + minimumTimeBetweenHeals) Heal(); }
    void OnKill(object _) { OnHitEnemy(); }
    void HealAllAtOnce() { if (executing) Heal(healable); }
    void OnCollected(float amount) { RemoveHealable(Mathf.RoundToInt(amount)); }
    void OnSubtankHeal() { RemoveHealable(1); }
}
