using System;
using System.Collections.Generic;
using UnityEngine;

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
