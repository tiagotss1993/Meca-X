using UnityEngine;

/// <summary>Porte de Attack.gd: sequência de animações; as que contêm "fire" chamam Fire(). Precisa do AbilityUser com animações por nome.</summary>
public abstract class X8Attack : X8Movement
{
    public string startSignal = "";
    public string[] animations = new string[0];
    protected int currentIndex;
    protected string currentAnimation = "";

    protected virtual void Start()
    {
        if (!active) return;
        Character.AnimationFinished += AnimationChange;
    }
    void OnDestroy() { if (Character) Character.AnimationFinished -= AnimationChange; }

    protected virtual bool ShouldStart() => !executing && Character.HasHealth;
    /// <summary>Chame quando a IA emitir o sinal 'startSignal' (no Godot ligado via ia.connect).</summary>
    public void StartBySignal() { if (ShouldStart()) { ExecuteOnce(); executing = true; } }

    public override bool StartCondition() => false;
    protected override bool EndCondition() => false;

    protected override void Setup() { currentIndex = 0; currentAnimation = ""; PlayOrFire(animations[currentIndex]); }
    protected override void Tick(float dt)
    {
        if (currentIndex < animations.Length) PlayOrFire(animations[currentIndex]); else EndAbility();
    }

    void PlayOrFire(string trigger)
    {
        if (trigger == currentAnimation) return;
        Character.PlayAnimation(trigger, 0); currentAnimation = trigger;
        if (FireCondition(trigger)) Fire();
    }
    protected virtual bool FireCondition(string trigger) => trigger.Contains("fire");
    protected virtual void Fire() { PlaySound(sound); }
    void AnimationChange(string anim) { if (executing) currentIndex++; }
}
