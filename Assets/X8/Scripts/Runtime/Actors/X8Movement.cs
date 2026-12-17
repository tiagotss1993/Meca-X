using UnityEngine;

/// <summary>Porte de Movement.gd: habilidade com helpers de movimento. Números em px/s no padrão Godot (y para baixo).</summary>
public abstract class X8Movement : X8Ability
{
    public const float DefaultGravity = 900f;
    public float horizontalVelocity = 90f;
    public float jumpVelocity = 320f;
    protected bool changedAnimation;
    protected float jumpPlusGroundVelocity, horizontalPlusGroundVelocity;
    float jumpcastTimer;
    const float JumpcastActivationTime = 0.05f;

    protected override void Initialize()
    {
        base.Initialize();
        jumpPlusGroundVelocity = GetJumpVelocity() - Character.GetFloorVelocity().y;
        horizontalPlusGroundVelocity = GetHorizontalVelocity() + Character.GetFloorVelocity().x * Character.GetDirection();
    }

    protected virtual float GetHorizontalVelocity() => horizontalVelocity;
    protected virtual float GetJumpVelocity() => jumpVelocity;

    protected void ProcessGravity(float dt, float gravity = DefaultGravity)
    {
        Character.AddVerticalSpeed(gravity * dt);
        if (Character.GetVerticalSpeed() > X8Actor.MaximumFallVelocity) Character.SetVerticalSpeed(X8Actor.MaximumFallVelocity);
    }
    protected void ProcessInvertedGravity(float dt, float gravity = -DefaultGravity) => Character.AddVerticalSpeed(gravity * dt);

    protected void SetMovementAndDirection(float hv) { SetDirectionAsPressedDirection(); Character.SetHorizontalSpeed(hv * Character.GetDirection()); }
    protected void SetMovementAndDirectionPlusGroundSpeed() { SetDirectionAsPressedDirection(); Character.SetHorizontalSpeed(horizontalPlusGroundVelocity * Character.GetDirection()); }

    protected void UpdateBonusHorizontalOnlyConveyor(float extra = 0f)
    {
        if (Character.IsOnFloor) Character.SetBonusHorizontalSpeed(Character.GetConveyorBeltSpeed() + extra);
    }
    protected void UpdateBonusHorizontalSpeed(float extra = 0f) =>
        Character.SetBonusHorizontalSpeed(Character.GetFloorVelocity().x + Character.GetConveyorBeltSpeed() + extra);
    protected void DecayBonusHorizontalSpeed(float rate = 0.975f) => Character.SetBonusHorizontalSpeed(Character.GetBonusHorizontalSpeed() * rate);
    protected void ZeroBonusHorizontalSpeed() => Character.SetBonusHorizontalSpeed(0f);

    protected void SetVerticalSpeed(float v, bool snap = true) => Character.SetVerticalSpeed(v, snap);
    protected float GetVerticalSpeed() => Character.GetVerticalSpeed();
    protected void ForceMovement(float hv) => Character.SetHorizontalSpeed(hv * Character.GetFacingDirection());
    protected void ForceMovementRegardlessOfDirection(float hv) => Character.SetHorizontalSpeed(hv);
    protected void SetHorizontalSpeed(float hv) => Character.SetHorizontalSpeed(hv);
    protected void IncrementMovementRegardlessOfDirection(float hv) => Character.AddHorizontalSpeed(hv);
    protected void ForceMovementTowardDirection(float hv, int dir) => Character.SetHorizontalSpeed(hv * dir);
    protected void SetDirection(int dir, bool update = false) => Character.SetDirection(dir, update);
    protected void SetDirectionAsPressedDirection() => Character.SetDirection(GetPressedDirection());

    protected bool FacingAWall() => Character.IsCollidingWithWall() == Character.GetFacingDirection();
    protected int GetFacingDirection() => Character.GetFacingDirection();
    protected bool PressingTowardsWall() { int w = Character.IsCollidingWithWall(); return w != 0 && w == GetPressedDirection(); }
    protected bool FacingInRangeForWalljump() { int w = Character.IsInReachForWalljump(); return w != 0 && w == Character.GetFacingDirection(); }

    protected void ChangeAnimationIfFalling(string anim)
    {
        if (changedAnimation || Character.GetAnimation() == "fall" || Character.GetVerticalSpeed() <= 0f) return;
        Character.PlayAnimation(anim); changedAnimation = true; SetShotPositionDuringFall();
    }
    protected virtual void SetShotPositionDuringAscension() { }
    protected virtual void SetShotPositionDuringFall() { }
    protected void ChangeAnimation(string anim) => Character.PlayAnimation(anim);

    protected override void OnInterrupt()
    {
        Character.SetHorizontalSpeed(0f); Character.SetVerticalSpeed(0f); ZeroBonusHorizontalSpeed();
    }

    protected bool DashInputNotTooLongAgo(float leeway) => GetTime() - Character.lastTimeDashed < leeway * 1000f;
    protected void OnDashPress() => Character.lastTimeDashed = GetTime();
    protected virtual void OnTouchFloor() { }
}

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
