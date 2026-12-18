using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Porte de BaseAbility.gd. Filha (GameObject) de um X8AbilityUser. Sobrescreva os ganchos
/// StartCondition / Setup / Tick / EndCondition / OnInterrupt / ResetCondition.
/// 'conflictingMoves' usa NOMES de GameObject de outras habilidades, mais "Anything" / "Nothing".
/// </summary>
public abstract class X8BaseAbility : MonoBehaviour
{
    public bool active = true;
    public bool debugLogs;
    public List<string> conflictingMoves = new List<string>();

    [HideInInspector] public bool executing;
    [HideInInspector] public float timer;
    [HideInInspector] public float lastTimeUsed;       // ms
    protected readonly X8CommandList commandList = new X8CommandList();
    X8AbilityUser character;
    AudioSource audioSource;
    string lastMessage;

    public X8AbilityUser Character => character ? character : (character = GetComponentInParent<X8AbilityUser>());

    public event Action<X8BaseAbility> AbilityStarted, AbilityEnded;
    public event Action Executed;

    public void Activate() => active = true;
    public void Deactivate() { Log("Deactivated"); active = false; }

    // ---- ganchos ----
    public virtual bool StartCondition() => true;
    protected virtual void Setup() { }
    protected virtual void Tick(float dt) { }
    protected virtual bool EndCondition() => true;
    protected virtual void OnInterrupt() { }
    protected virtual bool ResetCondition() => false;
    public virtual bool IsHighPriority() => false;

    public virtual bool ShouldExecute() => active && !ConflictingAbilities();

    public void ExecuteOnce()
    {
        if (!active) return;
        Log("Executing");
        AbilityStarted?.Invoke(this);
        StopAnyConflictingMoves();
        Initialize();
        Setup();
        commandList.ExecuteAll();
    }

    protected virtual void Initialize()
    {
        executing = true; timer = 0f; lastTimeUsed = GetTime();
        Character.executingMoves.Add(this);
        Executed?.Invoke();
    }

    public static float GetTime() => Time.time * 1000f;

    protected virtual void BeforeEveryFrame(float dt) { timer += dt; }

    public void ExecuteEachFrame(float dt)
    {
        if (!executing) return;
        BeforeEveryFrame(dt);
        if (ResetCondition()) ResetAbility();
        else if (EndCondition()) EndAbility();
        else Tick(dt);
    }

    public void EndAbility()
    {
        Log("Ending");
        Finalize_();
        Character.RemoveFromExecutingList(this);
        Character.EnableFloorSnap();
        AbilityEnded?.Invoke(this);
    }

    void ResetAbility() { Log("Resetting " + name); Finalize_(); ExecuteOnce(); }

    protected virtual void Finalize_()
    {
        executing = false; timer = 0f;
        OnInterrupt();
        commandList.UndoAll();
    }

    public virtual void Interrupt(string interruptor) { Log("Interrupted by " + interruptor); EndAbility(); }

    // ---- conflitos (idêntico ao Godot) ----
    bool ConflictingAbilities()
    {
        foreach (var ex in Character.executingMoves)
        {
            if (ex.name != name && SelfConflictsWithAnything(ex)) return true;
            if (SelfConflictsWith(ex)) return true;
            if (IsHigherPriority(ex)) { if (ConflictsWithNothing()) break; else return true; }
        }
        return false;
    }

    bool SelfConflictsWithAnything(X8BaseAbility ex) => ConflictsWithAnything() && !ex.ConflictsWithNothing();
    bool IsHigherPriority(X8BaseAbility ex) => ex.IsHighPriority() && ex.name != name;

    bool SelfConflictsWith(X8BaseAbility ex)
    {
        foreach (var c in conflictingMoves)
            if (ex.name == c)
            {
                if (ex.ConflictsWith(this)) Log("Found a mutual conflict with " + ex.name);
                else { Log("Cant execute, conflict: " + ex.name); return true; }
            }
        return false;
    }

    public bool ConflictsWith(X8BaseAbility move)
    {
        if (ConflictsWithAnything()) return true;
        foreach (var c in conflictingMoves) if (move.name.Contains(c)) return true;
        return false;
    }
    public bool ConflictsWithNothing() => conflictingMoves.Contains("Nothing");
    public bool ConflictsWithAnything() => conflictingMoves.Contains("Anything");

    void StopAnyConflictingMoves()
    {
        if (ConflictsWithNothing()) return;
        var toEnd = new List<X8BaseAbility>();
        foreach (var ex in Character.executingMoves)
        {
            if (IsHighPriority() && !ex.ConflictsWithNothing()) toEnd.Add(ex);
            if (ex.ConflictsWithAnything() || ex.ConflictsWith(this)) toEnd.Add(ex);
        }
        foreach (var m in toEnd) { Log("Interrupting " + m.name); m.Interrupt(name); }
    }

    // ---- utilidades ----
    protected void Log(string msg)
    {
        if (!debugLogs || msg == lastMessage) return;
        Debug.Log($"{transform.parent?.name}.{name}: {msg}", this); lastMessage = msg;
    }

    public bool IsInitialFrame() => timer < 1.1f * Time.fixedDeltaTime;

    protected void PlaySound(AudioClip clip = null, bool pitch = true)
    {
        if (!audioSource) audioSource = GetComponent<AudioSource>() ?? Character.GetComponentInChildren<AudioSource>();
        if (!audioSource) return;
        if (pitch) audioSource.pitch = UnityEngine.Random.Range(1f, 1.1f);
        if (clip != null && audioSource.clip != clip) audioSource.clip = clip;
        audioSource.Play();
    }
    protected void StopSound() { if (audioSource) audioSource.Stop(); }

    protected ParticleSystem[] GetAllParticles() => GetComponentsInChildren<ParticleSystem>();
    protected void EmitParticles(ParticleSystem p, bool value = true)
    {
        p.gameObject.SetActive(true); var e = p.emission; e.enabled = value; if (value) p.Play(); else p.Stop();
    }
}
