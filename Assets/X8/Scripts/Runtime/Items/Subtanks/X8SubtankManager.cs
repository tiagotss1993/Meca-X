using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// SubtankManager.gd + Subtank.gd. Coloque no player. Cada tanque = um item de "tanks" (X8SubtankData).
/// Guarda a vida de cada tanque em PlayerPrefs. Capacidade 24; cura 1 de vida a cada 0.06 s.
/// Eventos do Godot: add_to_subtank (X8Subtanks.AddToSubtank), use_any_subtank (UseAny), use_subtank (Use).
/// </summary>
public class X8SubtankManager : MonoBehaviour
{
    [Serializable]
    public class Tank
    {
        public X8SubtankData data;
        [NonSerialized] public bool active;
        [NonSerialized] public int currentHealth;
        [NonSerialized] public bool healing;
        [NonSerialized] public float timer, lastTimeIncreased;
        public string Id => data ? data.id : "";
        public int Capacity => data ? data.capacity : 24;
    }

    public PlayerController2D player;
    public List<Tank> tanks = new List<Tank>();
    public bool equipOnStart = true;                      // equipa os tanques que já estão no save (respeitando EquipSubtanks)

    [Header("Áudio")]
    public AudioSource audioSource;
    public AudioClip healClip;                            // 12 - MMX - X Life Gain        (-10 dB)
    public AudioClip chargeClip;                          // FX - Subtank Charge            (-8 dB, pitch 0.94)
    public AudioClip fullClip;                            // FX - Subtank Full              (-10 dB)
    public bool debugLogs;

    public event Action<Tank> Activated;
    public event Action<Tank> MaxCapacity;
    public event Action<Tank> FinishedHealing;
    public event Action MaxSubtankUsed;                   // max_subtank_used -> Damage.set_death_protection

    public bool Healing { get; private set; }

    const float HealVolume = 0.316f, ChargeVolume = 0.398f, FullVolume = 0.316f;

    void Awake()
    {
        if (!player) player = GetComponent<PlayerController2D>();
        if (!audioSource) audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
    }

    void OnEnable() { X8Subtanks.AddRequested += AddHealth; }
    void OnDisable() { X8Subtanks.AddRequested -= AddHealth; }

    void Start()
    {
        if (!equipOnStart || !X8Subtanks.EquipSubtanks) return;
        foreach (var t in tanks) if (t.data && X8Collectibles.Has(t.Id)) Activate(t);
    }

    // ------------------------------------------------------------------ equipar
    /// <summary>Player.equip_subtank(collectible).</summary>
    public void Equip(string id)
    {
        foreach (var t in tanks) if (t.Id == id) Activate(t);
    }

    void Activate(Tank t)
    {
        t.active = true;
        t.currentHealth = X8Subtanks.GetSavedHealth(t.Id);
        Log(t, "ativado, vida " + t.currentHealth);
        Activated?.Invoke(t);
        X8Subtanks.RaiseAdded();
    }

    public int GetCurrentHealth(string id)               // Player.get_subtank_current_health (-1 = não existe)
    {
        foreach (var t in tanks) if (t.Id == id) return t.currentHealth;
        return -1;
    }

    public Tank Get(string id) { foreach (var t in tanks) if (t.Id == id) return t; return null; }

    // ------------------------------------------------------------------ carregar
    /// <summary>SubtankManager.add_health: distribui a vida pelos tanques ativos; sobra passa ao próximo.</summary>
    public void AddHealth(float amount, bool hasPlayedSound = false)
    {
        float remaining = amount;
        bool sound = hasPlayedSound;
        foreach (var t in tanks)
        {
            if (remaining <= 0f) break;
            if (!t.active) continue;
            remaining = Add(t, remaining, sound);
            sound = false;
        }
    }

    float Add(Tank t, float amount, bool hasPlayedSound)
    {
        float excess = amount;
        if (t.currentHealth < t.Capacity)
        {
            t.currentHealth += Mathf.RoundToInt(amount);
            if (t.currentHealth >= t.Capacity)
            {
                excess = t.currentHealth - t.Capacity;
                t.currentHealth = t.Capacity;
                Play(fullClip, FullVolume);
                MaxCapacity?.Invoke(t);
            }
            else
            {
                if (!hasPlayedSound) Play(chargeClip, ChargeVolume, 0.94f);
                excess = 0f;
            }
            Log(t, "+" + amount + " -> " + t.currentHealth);
        }
        Save(t);
        return excess;
    }

    // ------------------------------------------------------------------ usar
    /// <summary>use_subtank(id): usado pelo menu de pausa. Retorna true se começou a curar.</summary>
    public bool Use(string id)
    {
        var t = Get(id);
        return t != null && StartUse(t);
    }

    /// <summary>use_any_subtank: uso em jogo. Para o jogo (GamePause), cura o primeiro tanque com vida e despausa 0.1 s depois.</summary>
    public void UseAny()
    {
        foreach (var t in tanks)
            if (t.active && t.currentHealth > 0) { StartCoroutine(UseAnyRoutine(t)); return; }
    }

    IEnumerator UseAnyRoutine(Tank t)
    {
        GamePause.Pause("subtank");
        if (StartUse(t))
        {
            while (t.healing) yield return null;
            yield return new WaitForSecondsRealtime(0.1f);
        }
        GamePause.Unpause("subtank");
    }

    bool StartUse(Tank t)
    {
        if (!t.active || t.currentHealth <= 0 || !player || player.CurrentHealth >= player.maxHealth) return false;
        Log(t, "começando a curar, vida " + t.currentHealth);
        t.healing = true;
        Healing = true;
        if (t.currentHealth >= t.Capacity) { MaxSubtankUsed?.Invoke(); if (player) player.SetDeathProtection(1); }
        return true;
    }

    void Update()
    {
        foreach (var t in tanks)
        {
            if (!t.healing) continue;
            t.timer += Time.unscaledDeltaTime;               // funciona também com o jogo pausado
            if (player.CurrentHealth < player.maxHealth && t.currentHealth > 0)
            {
                if (t.timer > t.lastTimeIncreased + 0.06f)
                {
                    player.Heal(1f);
                    t.lastTimeIncreased = t.timer;
                    t.currentHealth--;
                    Play(healClip, HealVolume);
                    Save(t);
                    X8Subtanks.RaiseHealthRestored();
                }
            }
            else
            {
                t.currentHealth = 0; t.lastTimeIncreased = 0f; t.timer = 0f;
                Save(t);
                t.healing = false;
                Healing = tanks.Exists(x => x.healing);
                FinishedHealing?.Invoke(t);
                Log(t, "terminou, tanque zerado");
            }
        }
    }

    // ------------------------------------------------------------------ util
    void Save(Tank t) { X8Subtanks.SetSavedHealth(t.Id, t.currentHealth); }
    void Play(AudioClip c, float vol, float pitch = 1f)
    {
        if (!c || !audioSource) return;
        audioSource.pitch = pitch;
        audioSource.PlayOneShot(c, vol);
    }
    void Log(Tank t, string m) { if (debugLogs) Debug.Log("Subtank " + t.Id + ": " + m); }

    /// <summary>Debug (Debugger.gd): pega um tanque que ainda não está ativo.</summary>
    public void DebugEquipNext()
    {
        foreach (var t in tanks)
            if (!t.active && t.data) { X8Collectibles.Add(t.Id); X8Subtanks.SetSavedHealth(t.Id, 0); Activate(t); return; }
    }

    public void DebugFillAll() { AddHealth(900f, true); }   // GameManager.fill_subtanks
}
