using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Porte de AbilityUser.gd: ator que executa habilidades (X8Ability filhas). As habilidades são coletadas dos
/// FILHOS do GameObject (como os nós filhos do Godot) e executadas a cada FixedUpdate.
/// Nomes importam: os conflitos entre habilidades usam o NOME do GameObject da habilidade.
/// </summary>
public class X8AbilityUser : X8Actor
{
    public readonly List<X8BaseAbility> moveset = new List<X8BaseAbility>();
    public readonly List<X8BaseAbility> executingMoves = new List<X8BaseAbility>();
    public X8BaseAbility lastUsedAbility;
    [HideInInspector] public float lastTimeDashed;      // ms (last_time_dashed)

    public event Action<X8BaseAbility> AbilityEnd;
    /// <summary>animation_finished do AnimatedSprite (só animações que não repetem).</summary>
    public event Action<string> AnimationFinished;

    // animação
    readonly Dictionary<string, AnimationClip> clips = new Dictionary<string, AnimationClip>();
    string currentAnim = "";
    bool finishedFired;

    protected override void Awake()
    {
        base.Awake();
        if (Anim && Anim.runtimeAnimatorController)
            foreach (var c in Anim.runtimeAnimatorController.animationClips) clips[c.name] = c;
        UpdateMoveset();
    }

    public void UpdateMoveset()
    {
        moveset.Clear();
        foreach (var ab in GetComponentsInChildren<X8BaseAbility>(true))
        {
            if (ab.transform.parent != transform) continue;              // só filhos diretos (get_children)
            if (ShouldAddToStartMoveset(ab)) { moveset.Add(ab); ab.AbilityEnded += OnAbilityEnded; }
        }
    }

    static bool ShouldAddToStartMoveset(X8BaseAbility ab) =>
        ab is X8Ability a && !Array.Exists(a.actions, x => x == "Event");

    protected override void PhysicsProcess(float dt)
    {
        base.PhysicsProcess(dt);
        if (!active) return;
        if (ShouldProcessAbilities())
        {
            StartExecutingMoves();
            ProcessExecutingMoves(dt);
        }
    }

    protected virtual bool ShouldProcessAbilities() => Visible || !HasHealth;

    void StartExecutingMoves() { foreach (var m in moveset.ToArray()) TryExecution(m); }

    public void TryExecution(X8BaseAbility move, bool logs = false)
    {
        if (move.active && !move.executing)
        {
            if (move.StartCondition() && move.ShouldExecute()) move.ExecuteOnce();
            else if (logs) Debug.Log(move.name + ": Can't be executed, false ShouldExecute or StartCondition");
        }
        else if (logs) Debug.Log(move.name + ": Can't be executed as it is already in executingMoves");
    }

    void ProcessExecutingMoves(float dt) { foreach (var m in executingMoves.ToArray()) m.ExecuteEachFrame(dt); }

    public void RemoveFromExecutingList(X8BaseAbility move)
    {
        executingMoves.Remove(move);
        if (!move.ConflictsWithNothing()) lastUsedAbility = move;
    }

    public string GetLastUsedAbility() => lastUsedAbility == null ? "" : lastUsedAbility.name;

    // ------------------------------------------------------------------ animação
    void Update()
    {
        // animation_finished: dispara 1x quando um clip sem loop termina
        if (!Anim || finishedFired || string.IsNullOrEmpty(currentAnim)) return;
        var st = Anim.GetCurrentAnimatorStateInfo(0);
        if (!st.IsName(currentAnim)) return;
        if (clips.TryGetValue(currentAnim, out var clip) && clip.isLooping) return;
        if (st.normalizedTime >= 1f) { finishedFired = true; AnimationFinished?.Invoke(currentAnim); }
    }

    public string GetAnimation() => currentAnim;

    public void PlayAnimation(string anim, int frame = 0)
    {
        if (!Anim || string.IsNullOrEmpty(anim)) return;
        float t = 0f;
        if (frame > 0 && clips.TryGetValue(anim, out var c)) t = Mathf.Clamp01(frame / Mathf.Max(1f, c.frameRate * c.length));
        Anim.speed = 1f;
        Anim.Play(anim, 0, t);
        currentAnim = anim; finishedFired = false;
    }

    public void PlayAnimationOnce(string anim) { if (GetAnimation() != anim) PlayAnimation(anim, 0); }

    public void PlayAnimationBackwards(string anim)
    {
        if (GetAnimation() == anim || !Anim) return;
        Anim.Play(anim, 0, 1f); currentAnim = anim; finishedFired = true;     // sem velocidade negativa no Animator: pula para o fim
    }

    public void InterruptAllMoves()
    {
        foreach (var m in executingMoves.ToArray()) m.EndAbility();
        if (Anim) Anim.speed = 0f;      // "animatedSprite.playing = false" do Godot (próximo PlayAnimation volta a 1)
    }

    // ------------------------------------------------------------------ consultas
    public bool IsExecuting(string ability) => executingMoves.Exists(m => m.name == ability);
    public bool IsExecutingEither(string[] list) => executingMoves.Exists(m => Array.IndexOf(list, m.name) >= 0);
    public List<X8BaseAbility> GetExecutingAbilities() => executingMoves;
    public string GetExecutingAbilitiesNames() => string.Join(", ", executingMoves.ConvertAll(m => m.name));
    public X8BaseAbility GetExecutingAbility(string a) => executingMoves.Find(m => m.name == a);
    public X8BaseAbility GetAbility(string a) => moveset.Find(m => m.name == a);

    public void ForceExecute(string ability)
    {
        var m = moveset.Find(x => x.name == ability);
        if (m != null) m.ExecuteOnce(); else Debug.LogWarning(name + ": Trying to execute non existent ability: " + ability);
    }
    public void ForceEnd(string ability)
    {
        var m = moveset.Find(x => x.name == ability);
        if (m != null) m.EndAbility(); else Debug.LogWarning(name + ": Trying to end non existent ability: " + ability);
    }

    void OnAbilityEnded(X8BaseAbility a) => AbilityEnd?.Invoke(a);

    // ------------------------------------------------------------------ input (sobrescrito por personagens controláveis)
    public virtual bool GetActionPressed(string action) => false;
    public virtual bool GetActionJustPressed(string action) => false;
    public virtual bool GetActionJustReleased(string action) => false;
    public virtual float GetActionStrength(string action) => 0f;
    public virtual int GetPressedAxis() => 0;

    /// <summary>shot_position do Godot (Transform filho). Habilidades ajustam via X8AddVectorCmd.</summary>
    public Transform shotPosition;
}
