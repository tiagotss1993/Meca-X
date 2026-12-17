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

/// <summary>
/// Porte de Ability.gd: BaseAbility ativada por input (actions), por tempo ("Always") ou por evento ("Event").
/// 'actions' vazio = sempre; contendo "Event" = só via ForceExecute/ExecuteOnce.
/// </summary>
public abstract class X8Ability : X8BaseAbility
{
    public string[] actions = new string[0];
    public string animation;
    public AudioClip sound;

    [HideInInspector] public string action = "action name";
    [HideInInspector] public float input;
    string lastPressedInput = "";
    float lastTimePressed;
    [HideInInspector] public bool hasLetGoOfInput;

    public override bool ShouldExecute()
    {
        if (active && (CheckAllActionsForInput() || ShouldExecuteOnHold()) && !ConflictingAbilitiesPublic())
        {
            input = GetActionValue();
            return true;
        }
        return false;
    }

    // BaseAbility.ConflictingAbilities é privado; reexpõe via ShouldExecute da base (sem checar input)
    bool ConflictingAbilitiesPublic() => !base.ShouldExecute();

    protected virtual bool ShouldExecuteOnHold() => false;

    protected override void Initialize()
    {
        base.Initialize();
        if (sound) PlaySound(sound);
        if (!string.IsNullOrEmpty(animation)) PlayAnimation(animation);
        var adj = GetShotAdjustPosition();
        if (adj != Vector2.zero) AdjustShotPosition(adj);
    }

    protected override void Finalize_() { hasLetGoOfInput = false; base.Finalize_(); }

    protected override void BeforeEveryFrame(float dt)
    {
        base.BeforeEveryFrame(dt);
        input = GetActionValue();
        if (input == 0f) hasLetGoOfInput = true;
    }

    public bool CheckForPressed()
    {
        if (IsAlwaysInput()) return true;
        if (!IsEventBased())
            foreach (var e in actions) if (Character.GetActionPressed(e)) { action = e; return true; }
        return false;
    }

    bool IsEventBased() { foreach (var e in actions) if (e == "Event") { action = "Event"; return true; } return false; }
    bool IsAlwaysInput() { if (actions.Length == 0) { action = "Always"; return true; } return false; }

    void FixedUpdate()
    {
        if (active && HasInputBuffer()) SaveLastTimePressed();
    }

    void SaveLastTimePressed()
    {
        foreach (var e in actions)
            if (Character.GetActionJustPressed(e)) { lastPressedInput = e; lastTimePressed = GetTime(); }
    }

    bool CheckAllActionsForInput()
    {
        if (IsEventBased()) return false;
        if (IsAlwaysInput()) return true;
        if (!ShouldExecuteOnHold())
        {
            foreach (var e in actions) if (GetActionJustPressed(e)) { action = e; return true; }
        }
        else
        {
            foreach (var e in actions) if (GetActionPressed(e)) { action = e; return true; }
        }
        if (HasInputBuffer() && WasUsedRecently())
            foreach (var e in actions) if (GetActionPressed(e) && WasPressedRecently(e)) return true;
        return false;
    }

    protected bool HasInputBuffer() => GetActivationLeewayTime() > 0f;
    protected virtual float GetActivationLeewayTime() => 0f;

    protected virtual bool ShouldAlwaysListenToInputs() => false;
    bool GetActionJustPressed(string e) => ShouldAlwaysListenToInputs() ? X8Input.IsActionDown(e) : Character.GetActionJustPressed(e);
    protected bool GetActionPressed(string e) => ShouldAlwaysListenToInputs() ? X8Input.IsActionHeld(e) : Character.GetActionPressed(e);
    protected bool GetActionJustReleased(string e) => ShouldAlwaysListenToInputs() ? X8Input.IsActionUp(e) : Character.GetActionJustReleased(e);

    bool WasUsedRecently() => GetTime() > lastTimeUsed + GetActivationLeewayTime() * 1000f;
    bool WasPressedRecently(string a) => a == lastPressedInput && (GetTime() - lastTimePressed) / 1000f < GetActivationLeewayTime();

    protected void PlayAnimation(string anim) => Character.PlayAnimation(anim);
    protected void PlayAnimationOnce(string anim) => Character.PlayAnimationOnce(anim);
    protected int GetPressedDirection() => Character.GetPressedAxis();
    protected bool IsInputHappening() => input > 0f;

    float GetActionValue()
    {
        if (action == "Always" || action == "Event" || action == "action name") return 1f;
        return Character.GetActionStrength(action);
    }

    protected virtual Vector2 GetShotAdjustPosition() => Vector2.zero;        // px Godot (y para baixo)
    void AdjustShotPosition(Vector2 adj)
    {
        if (Character.shotPosition) commandList.Add(new X8AddVectorCmd(Character.shotPosition, adj));
    }

    /// <summary>set_camera_offset: desloca a câmera à frente do personagem (px Godot).</summary>
    protected void SetCameraOffset(float horizontalOffset = 32f, float duration = 0.5f) =>
        X8GameEvents.EmitCameraOffset(new Vector2(horizontalOffset * Character.GetFacingDirection(), 0f) / X8Tools.PPU, duration);
    protected void DisableCameraOffset() { Log("Disabling camera offset"); SetCameraOffset(0f); }
}
