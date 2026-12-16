using System;
using UnityEngine;

/// <summary>
/// Port para Unity (2D) das movimentações do Mega-Man-X8-16-bit (Godot 3 / GDScript):
/// Idle, Walk, Jump, Fall, Dash, DashJump, AirDash, WallSlide, WallJump, DashWallJump,
/// AirJump (opcional), Shot/Charge, Damage e Climb (escada - não existe no original).
///
/// Chão, parede, teto e escada são detectados por colisores (BoxCast / Raycast / OverlapBox),
/// sem depender de animação.
///
/// SETUP:
///  1. Objeto do jogador com Rigidbody2D (Dynamic) + BoxCollider2D. O script força gravityScale = 0,
///     rotação congelada e material sem atrito.
///  2. Coloque o jogador numa layer que NÃO esteja em groundMask.
///  3. Chão e paredes: colisores nas layers de groundMask. Escada: ver Ladder.cs (layer em ladderMask).
///  4. Input Manager legado: "Horizontal", "Vertical", "Jump", "Fire1" (tiro), "Fire3" (dash).
///     Para o novo Input System, troque só o método ReadInput().
///  5. Todos os valores de velocidade/distância estão em PIXELS (como no original) e são divididos
///     por pixelsPerUnit. Ajuste pixelsPerUnit para o PPU dos seus sprites.
/// </summary>
[RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
public class PlayerController2D : MonoBehaviour, IDamageable
{
    public enum State { Idle, Walk, Jump, Fall, Dash, AirDash, WallSlide, WallJump, Climb, Damage }

    // ------------------------------------------------------------------ Configuração
    [Header("Escala")]
    public float pixelsPerUnit = 16f;

    [Header("Detecção (colisores)")]
    public LayerMask groundMask;
    public LayerMask ladderMask;
    public float groundCheckDistance = 0.06f;
    public float ceilingCheckDistance = 0.06f;
    public float wallSkin = 0.06f;          // distância extra do raycast lateral para "encostando"
    public float wallJumpReach = 0.15f;     // alcance extra para poder dar walljump (is_in_reach_for_walljump)
    [Range(0f, 1f)] public float wallNormalThreshold = 0.75f;

    [Header("Movimento (pixels/s)")]
    public float walkSpeed = 90f;
    public float dashSpeed = 210f;
    public float jumpSpeed = 320f;
    public float gravity = 900f;
    public float maxFallSpeed = 375f;

    [Header("Pulo")]
    public float maxJumpTime = 0.625f;
    [Range(0f, 1f)] public float fullSpeedProportion = 0.19f;
    public float coyoteTime = 0.1f;
    public float jumpBuffer = 0.1f;
    public int maxAirJumps = 0;
    public float airJumpSpeed = 190f;
    [Range(0f, 1f)] public float airJumpFullSpeedProportion = 0.3f;   // Player.tscn AirJump.fullspeed_proportion

    [Header("Dash")]
    public float dashDuration = 0.55f;
    public float airDashDuration = 0.475f;
    public float dashInvulnerability = 0f;        // Dash.invulnerability_duration (pernas Hermes = 0.475)
    public int maxAirDashes = 1;
    public float dashBuffer = 0.1f;
    public Collider2D normalHurtbox;        // opcional: hurtbox em pé
    public Collider2D dashHurtbox;          // opcional: hurtbox reduzida durante o dash

    [Header("Parede")]
    public float wallSlideStartDelay = 0.16f;
    public float wallSlideSpeed = 90f;
    public float wallJumpStartDelay = 0.116f;            // Player.tscn WallJump.start_delay
    public float wallJumpMoveAwayDuration = 0.15f;       // WallJump.move_away_duration
    public float dashWallJumpMoveAwayDuration = 0.134f;  // DashWallJump.move_away_duration
    public float wallJumpMinUpwardsTime = 0.235f;        // minimum_upwards_time (WallJump/DashWallJump)
    public float wallJumpMoveAwaySpeed = 75f;
    public float wallSlideBlockTime = 0.15f;

    [Header("Escada")]
    public float climbSpeed = 90f;
    public bool canJumpOffLadder = true;

    [Header("Tiro")]
    public Transform shotPoint;
    public Projectile[] shotPrefabs;        // [0]=lemon, [1]=médio, [2]=carregado, [3]=super (opcional)
    public int maxShotsAlive = 3;
    [HideInInspector] public IShotOverride shotOverride;   // definido pelo WeaponSwitcher
    public float armPointDuration = 0.3f;
    public float minimumChargeTime = 0.75f;      // Player.tscn (Charge.gd default 0.5)
    public float level3Charge = 2.0f;            // Player.tscn (default 1.75)
    public float level4Charge = 3.0f;            // Player.tscn (default 2.75)
    [Range(0f, 1f)] public float chargeTimeReduction = 0f;   // Icarus head = 0
    public bool upgradedCannon = false;          // Shot.upgraded: nível 3 (super) só com braço Hermes/Icarus

    [Header("Dano")]
    public float maxHealth = 16f;                // Player.tscn: max_health = 16 (cada coração +2, 8 corações = 32)
    public float damageDuration = 0.6f;
    public float invulnerabilityTime = 1.75f;    // Player.tscn Damage
    public float knockbackHorizontal = 45f;      // Player.tscn Damage.horizontal_velocity
    public float knockbackVertical = 190f;       // Player.tscn Damage.jump_velocity
    [Range(0f, 100f)] public float damageReduction = 0f;   // Icarus body = 50 (%)
    public bool preventKnockbacks = false;       // Icarus body: sem knockback, só uma pausa de 0.15 s

    [Header("Input (Input Manager legado)")]
    public string horizontalAxis = "Horizontal";
    public string verticalAxis = "Vertical";
    public string jumpButton = "Jump";
    public string dashButton = "Fire3";
    public string fireButton = "Fire1";

    [Header("Visual (opcional)")]
    public Transform visual;                // recebe o flip (localScale.x = facing)

    // ------------------------------------------------------------------ Estado público
    public State Current { get; private set; } = State.Fall;
    public int Facing { get; private set; } = 1;
    public bool IsGrounded { get; private set; }
    /// <summary>Velocidade vertical em px/s com y PARA CIMA (Godot: get_vertical_speed é y para baixo).</summary>
    public float VerticalSpeed => vel.y;
    public float HorizontalSpeed => vel.x;
    public bool IsShooting => shootTimer > 0f;
    public bool IsCharging => chargeTime >= minimumChargeTime * (1f - chargeTimeReduction);
    public int ChargeLevel => GetChargeLevel();
    public bool DashFalling => dashFall;
    public float CurrentHealth { get; private set; }
    public Vector2 BonusVelocity;           // esteira/plataforma móvel (pixels/s), definido por fora

    public event Action<State, State> StateChanged;   // (antigo, novo)
    public event Action Landed;
    public event Action Jumped;
    public event Action AirJumped;                     // pulo extra no ar (reinicia a animação "jump")
    public event Action<Projectile, int> ShotFired;    // (projétil, nível de carga)
    public event Action<float> Damaged;
    public event Action Died;
    public event Action AtMaxHealth;                   // at_max_hp
    public event Action<float> Healed;                 // (quantidade pedida)

    // ------------------------------------------------------------------ Internos
    Rigidbody2D rb;
    BoxCollider2D col;
    Vector2 vel;                            // pixels/s, y para CIMA
    float stateTime;

    // input
    int moveX;
    float moveY;
    bool jumpHeld, dashHeld, fireHeld, fireDown;
    float jumpPressedAt = -10f, dashPressedAt = -10f, lastDashPress = -10f;

    // sensores
    bool wasGrounded;
    Collider2D groundCollider;
    bool ceilingHit;
    float timeSinceGrounded;
    bool lowWallCastEnabled = true;
    float lowCastTimer;

    // habilidades
    bool dashFall, jumpedSinceGround;
    int airDashCount, airJumpCount;
    float jumpHSpeed;
    float fullSpeedTime, slowdownTime;
    bool stoppedAscent;
    float ascentVerticalSpeed;
    float ascentFullSpeedProportion = 0.19f;
    int prevMoveX;
    bool leftGround;
    bool startedFromIdle;
    bool airDashLetGo;
    int airDashInitialDir;
    int wallJumpDir;                        // direção para longe da parede
    bool dashWallJump;
    float wallSlideBlock;
    int wallGrabDir;
    Ladder ladder;
    float invulnerableUntil;
    int damageDir;

    // tiro
    float chargeTime, shootTimer;
    int shotsAlive;

    // ================================================================== Unity
    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        col = GetComponent<BoxCollider2D>();
        rb.gravityScale = 0f;
        rb.freezeRotation = true;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        var mat = new PhysicsMaterial2D("NoFriction") { friction = 0f, bounciness = 0f };
        rb.sharedMaterial = mat;
        col.sharedMaterial = mat;
        CurrentHealth = maxHealth;
        airDashCount = maxAirDashes;
        airJumpCount = maxAirJumps;
        SetHurtbox(false);
    }

    void Update()
    {
        ReadInput();
    }

    /// <summary>Troque aqui para usar o novo Input System.</summary>
    void ReadInput()
    {
        if (InputLocked)                                   // cutscene_deactivate: ignora tudo
        {
            moveX = 0; moveY = 0; jumpHeld = dashHeld = fireHeld = false; fireDown = false;
            return;
        }
        prevMoveX = moveX;
        float ax = X8Input.GetAxisRaw(horizontalAxis);
        moveX = ax > 0.3f ? 1 : ax < -0.3f ? -1 : 0;
        moveY = X8Input.GetAxisRaw(verticalAxis);

        if (X8Input.GetButtonDown(jumpButton)) jumpPressedAt = Time.time;
        if (X8Input.GetButtonDown(dashButton)) { dashPressedAt = Time.time; lastDashPress = Time.time; }
        if (X8Input.GetButtonDown(fireButton)) fireDown = true;
        jumpHeld = X8Input.GetButton(jumpButton);
        dashHeld = X8Input.GetButton(dashButton);
        fireHeld = X8Input.GetButton(fireButton);
    }

    void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime;
        stateTime += dt;

        if (ForcedMovement)                                // porta/cutscene move o jogador por fora (force_movement)
        {
            vel = Vector2.zero;
            SenseGround(dt);
            ApplyVelocity();
            return;
        }

        SenseGround(dt);
        SenseCeiling();
        UpdateLowCast(dt);
        if (wallSlideBlock > 0f) wallSlideBlock = Mathf.Max(0f, wallSlideBlock - dt);

        switch (Current)
        {
            case State.Idle: TickIdle(); break;
            case State.Walk: TickWalk(); break;
            case State.Jump: TickJump(dt); break;
            case State.Fall: TickFall(dt); break;
            case State.Dash: TickDash(); break;
            case State.AirDash: TickAirDash(); break;
            case State.WallSlide: TickWallSlide(); break;
            case State.WallJump: TickWallJump(dt); break;
            case State.Climb: TickClimb(); break;
            case State.Damage: TickDamage(dt); break;
        }

        TickShooting(dt);
        ApplyVelocity();
        fireDown = false;
    }

    // ================================================================== Sensores (colisores)
    float U(float px) => px / pixelsPerUnit;

    void SenseGround(float dt)
    {
        wasGrounded = IsGrounded;
        Bounds b = col.bounds;
        Vector2 size = new Vector2(b.size.x * 0.9f, 0.02f);
        Vector2 origin = new Vector2(b.center.x, b.min.y + 0.02f);
        RaycastHit2D hit = Physics2D.BoxCast(origin, size, 0f, Vector2.down, groundCheckDistance + 0.02f, groundMask);

        // vel.y > 0 = subindo (pulo): não conta como chão (também evita falso chão em plataformas one-way)
        IsGrounded = hit.collider != null && hit.normal.y > 0.7f && vel.y <= 0.01f;
        groundCollider = IsGrounded ? hit.collider : null;

        if (IsGrounded)
        {
            timeSinceGrounded = 0f;
            if (!wasGrounded) OnLand();
        }
        else timeSinceGrounded += dt;
    }

    void OnLand()
    {
        dashFall = false;
        jumpedSinceGround = false;
        airDashCount = maxAirDashes;
        airJumpCount = maxAirJumps;
        Landed?.Invoke();
    }

    void SenseCeiling()
    {
        Bounds b = col.bounds;
        Vector2 size = new Vector2(b.size.x * 0.8f, 0.02f);
        Vector2 origin = new Vector2(b.center.x, b.max.y - 0.02f);
        RaycastHit2D hit = Physics2D.BoxCast(origin, size, 0f, Vector2.up, ceilingCheckDistance + 0.02f, groundMask);
        ceilingHit = hit.collider != null && hit.normal.y < -0.7f;
    }

    // Os raycasts baixos de walljump ficam desligados no chão e voltam 0.05s depois de cair (igual ao original)
    void UpdateLowCast(float dt)
    {
        if (IsGrounded || Current == State.Dash || Current == State.Walk || Current == State.Idle)
        {
            lowWallCastEnabled = false; lowCastTimer = 0f;
        }
        else if (!lowWallCastEnabled)
        {
            lowCastTimer += dt;
            if (lowCastTimer > 0.05f) lowWallCastEnabled = true;
        }
    }

    // alturas dos 3 raycasts: cabeça, meio, pés (fração da altura do colisor)
    static readonly float[] CastHeights = { 0.85f, 0.5f, 0.12f };

    bool WallAt(int side, float extra, bool includeFeet, bool lowOnlyIfEnabled)
    {
        Bounds b = col.bounds;
        int count = includeFeet ? 3 : 2;
        for (int i = 0; i < count; i++)
        {
            if (i == 2 && lowOnlyIfEnabled && !lowWallCastEnabled) continue;
            Vector2 origin = new Vector2(b.center.x, b.min.y + b.size.y * CastHeights[i]);
            RaycastHit2D hit = Physics2D.Raycast(origin, new Vector2(side, 0f), b.extents.x + extra, groundMask);
            if (hit.collider != null && Mathf.Abs(hit.normal.x) > wallNormalThreshold && hit.normal.x * side < 0f)
                return true;
        }
        return false;
    }

    /// <summary>is_colliding_with_wall: -1 esquerda, 1 direita, 0 nenhuma.</summary>
    int CollidingWall(bool includeFeet = true)
    {
        if (WallAt(1, wallSkin, includeFeet, false)) return 1;
        if (WallAt(-1, wallSkin, includeFeet, false)) return -1;
        return 0;
    }

    /// <summary>is_in_reach_for_walljump.</summary>
    int WallInReach()
    {
        if (WallAt(1, wallJumpReach, true, true)) return 1;
        if (WallAt(-1, wallJumpReach, true, true)) return -1;
        return 0;
    }

    bool FacingWall() => CollidingWall() == Facing;
    bool PressingTowardsWall() { int w = CollidingWall(); return w != 0 && w == moveX; }

    // ================================================================== Utilidades de estado
    void ChangeState(State next)
    {
        if (next == Current) return;
        State prev = Current;
        ExitState(prev, next);
        Current = next;
        stateTime = 0f;
        EnterState(next, prev);
        StateChanged?.Invoke(prev, next);
    }

    void ExitState(State s, State next)
    {
        switch (s)
        {
            case State.Dash: SetHurtbox(false); break;
            case State.Climb:
                SetLadderPlatformIgnored(false);
                ladder = null;
                break;
            case State.WallSlide:
                vel.x = 0f;
                if (vel.y < 0f) vel.y = Mathf.Max(vel.y, -40f); // Interrupt: vertical_speed(40)
                break;
            case State.AirDash:
                if (!IsGrounded) dashFall = true;               // start_dashfall()
                break;
        }
    }

    void EnterState(State s, State prev)
    {
        switch (s)
        {
            case State.Idle: vel.x = 0f; vel.y = 0f; break;
            case State.Walk: startedFromIdle = prev == State.Idle; vel.y = 0f; break;
            case State.Fall: break;
            case State.Dash:
                if (moveX != 0) Facing = moveX;
                SetHurtbox(true);
                if (dashInvulnerability > 0f) invulnerableUntil = Mathf.Max(invulnerableUntil, Time.time + dashInvulnerability);
                vel.y = 0f;
                dashPressedAt = -10f;
                break;
            case State.AirDash:
                airDashCount--;
                airJumpCount--;                          // sinal "airdash" -> ExtraDashJump.reduce_air_jumps
                if (moveX != 0) Facing = moveX;
                airDashInitialDir = Facing;
                airDashLetGo = false;
                vel.y = 0f;
                lowWallCastEnabled = true;
                dashPressedAt = -10f;
                break;
            case State.WallSlide:
                Facing = -moveX;                                // olha para longe da parede
                wallGrabDir = moveX;
                airDashCount = maxAirDashes;
                airJumpCount = maxAirJumps;
                dashFall = false;
                break;
            case State.Damage:
                vel = new Vector2(damageDir * knockbackHorizontal, knockbackVertical);
                break;
        }
    }

    void SetHurtbox(bool dashing)
    {
        if (normalHurtbox) normalHurtbox.enabled = !dashing;
        if (dashHurtbox) dashHurtbox.enabled = dashing;
    }

    void UpdateFacingFromInput()
    {
        if (moveX != 0) Facing = moveX;
    }

    bool JumpBuffered => Time.time - jumpPressedAt <= jumpBuffer;
    bool DashBuffered => Time.time - dashPressedAt <= dashBuffer;
    void ConsumeJump() => jumpPressedAt = -10f;

    void ApplyGravity(float dt, float g = -1f)
    {
        if (g < 0f) g = gravity;
        vel.y -= g * dt;
        if (vel.y < -maxFallSpeed) vel.y = -maxFallSpeed;
    }

    void ApplyVelocity()
    {
        if (IsGrounded && vel.y < 0f && Current != State.Climb) vel.y = 0f;
        Vector2 v = (vel + BonusVelocity) / pixelsPerUnit;
#if UNITY_6000_0_OR_NEWER
        rb.linearVelocity = v;
#else
        rb.velocity = v;
#endif
        if (visual)
        {
            Vector3 s = visual.localScale;
            s.x = Mathf.Abs(s.x) * Facing;
            visual.localScale = s;
        }
        if (shotPoint)
        {
            Vector3 p = shotPoint.localPosition;
            p.x = Mathf.Abs(p.x) * Facing;
            shotPoint.localPosition = p;
        }
    }

    // ================================================================== Idle / Walk
    // Ações comuns de quem está no chão. Retorna true se mudou de estado.
    bool GroundTransitions(bool allowDash = true)
    {
        if (!IsGrounded && timeSinceGrounded > 0.02f) { ChangeState(State.Fall); return true; }
        if (TryClimb()) return true;

        if (JumpBuffered && StartJump(true)) return true;

        if (allowDash && DashBuffered && !FacingWallWith(moveX != 0 ? moveX : Facing))
        { ChangeState(State.Dash); return true; }
        return false;
    }

    bool FacingWallWith(int dir) => dir != 0 && CollidingWall() == dir;

    void TickIdle()
    {
        if (GroundTransitions()) return;
        UpdateFacingFromInput();
        vel.x = 0f; vel.y = 0f;

        if (moveX != 0 && CollidingWall(false) != moveX) ChangeState(State.Walk);
    }

    void TickWalk()
    {
        if (GroundTransitions()) return;
        UpdateFacingFromInput();

        bool blocked = moveX != 0 && CollidingWall(false) == moveX;
        if (moveX == 0 || blocked) { ChangeState(State.Idle); return; }

        float speed = (stateTime < 0.08f && startedFromIdle) ? walkSpeed / 4f : walkSpeed;
        vel.x = moveX * speed;
        vel.y = 0f;
    }

    // ================================================================== Jump
    /// <summary>Pulo normal / dash jump. fromGround=true respeita coyote time e dash jump.</summary>
    bool StartJump(bool fromGround)
    {
        if (fromGround)
        {
            if (jumpedSinceGround) return false;
            if (!(IsGrounded || timeSinceGrounded < coyoteTime)) return false;
        }
        bool dashJump = dashHeld && Time.time - lastDashPress < dashDuration;
        jumpHSpeed = dashJump ? dashSpeed : walkSpeed;
        if (dashJump) airDashCount--;                // DashJump._Setup -> dashjump_signal -> AirDash.reduce_airdash_count

        ConsumeJump();
        jumpedSinceGround = true;
        ResetAscent(jumpSpeed);
        vel.y = 0f;
        leftGround = false;
        ChangeState(State.Jump);
        Jumped?.Invoke();
        return true;
    }

    /// <summary>
    /// ExtraDashJump.gd: pulo extra no ar. Animação "jump" (reiniciada). Com dash apertado: 210 px/s e conta como dash jump
    /// (sinal "dashjump" gasta 1 air dash); sem dash: 90 px/s. Dashfall só se saiu a 210.
    /// </summary>
    bool TryAirJump()
    {
        if (airJumpCount <= 0) return false;
        airJumpCount--;
        ConsumeJump();
        bool dashing = dashHeld;
        jumpHSpeed = dashing ? dashSpeed : walkSpeed;
        if (dashing) airDashCount--;                 // character.dashjump_signal() -> AirDash.reduce_airdash_count
        ResetAscent(airJumpSpeed, airJumpFullSpeedProportion);
        vel.y = 0f;
        leftGround = true;
        ChangeState(State.Jump);
        stateTime = 0f;
        Jumped?.Invoke();
        AirJumped?.Invoke();
        return true;
    }

    void ResetAscent(float speed, float fullSpeedProp = -1f)
    {
        ascentVerticalSpeed = speed;
        ascentFullSpeedProportion = fullSpeedProp >= 0f ? fullSpeedProp : fullSpeedProportion;
        fullSpeedTime = 0f;
        slowdownTime = 0f;
        stoppedAscent = false;
    }

    float SlowdownValue()
    {
        float sv = (maxJumpTime - fullSpeedTime) - slowdownTime / (maxJumpTime - fullSpeedTime);
        return sv < 0f ? 0f : sv;
    }

    // Subida com velocidade cheia no começo e desaceleração depois (Jump.ascent_with_slowdown_after_delay)
    void Ascend(float dt)
    {
        if (stoppedAscent) return;
        float sv = SlowdownValue();
        if (sv == 0f) return;
        if (fullSpeedTime / maxJumpTime < ascentFullSpeedProportion)
        {
            vel.y = ascentVerticalSpeed;
            fullSpeedTime += dt;
        }
        else
        {
            vel.y = ascentVerticalSpeed * sv;
            slowdownTime += dt;
        }
    }

    void ReleaseJumpCutsAscent()
    {
        if (vel.y > 0f && !jumpHeld) { vel.y = 0f; stoppedAscent = true; }
    }

    void TickJump(float dt)
    {
        if (!IsGrounded) leftGround = true;

        if (ceilingHit && vel.y > 0f) { vel.y = 0f; stoppedAscent = true; }
        if (stateTime > 0f) ReleaseJumpCutsAscent();
        Ascend(dt);
        ApplyGravity(dt);

        UpdateFacingFromInput();
        vel.x = moveX * jumpHSpeed;

        if (AirActions(true)) return;

        if (vel.y < 0f)
        {
            if (jumpHSpeed > walkSpeed) dashFall = true;
            ChangeState(State.Fall);
            return;
        }
        if (IsGrounded && leftGround && vel.y <= 0.01f) ChangeState(State.Idle);
    }

    // ================================================================== Fall
    void TickFall(float dt)
    {
        ApplyGravity(dt);
        UpdateFacingFromInput();
        vel.x = moveX * (dashFall ? dashSpeed : walkSpeed);

        if (IsGrounded) { ChangeState(State.Idle); return; }
        AirActions(false);
    }

    // Ações disponíveis no ar (Fall/Jump/AirDash...). Retorna true se mudou de estado.
    bool AirActions(bool inJump)
    {
        if (TryClimb()) return true;

        // WallJump / DashWallJump
        int reach = WallInReach();
        if (reach != 0 && JumpBuffered && !(inJump && stateTime < 0.05f))
        {
            StartWallJump(reach);
            return true;
        }

        // coyote jump (queda sem ter pulado)
        if (!inJump && JumpBuffered && timeSinceGrounded < coyoteTime && !jumpedSinceGround)
            return StartJump(true);

        // air jump (ExtraDashJump.gd)
        if (JumpBuffered && reach == 0 && timeSinceGrounded > coyoteTime && (!inJump || vel.y <= 0f) && TryAirJump())
            return true;

        // air dash
        if (DashBuffered && airDashCount > 0 && !IsGrounded && !FacingWallWith(moveX != 0 ? moveX : Facing))
        {
            ChangeState(State.AirDash);
            return true;
        }

        // wall slide: caindo, encostado e apertando para a parede
        if (!IsGrounded && wallSlideBlock <= 0f && vel.y < 0f && moveX != 0 && CollidingWall() == moveX)
        {
            ChangeState(State.WallSlide);
            return true;
        }
        return false;
    }

    // ================================================================== Dash (chão)
    void TickDash()
    {
        if (!IsGrounded && timeSinceGrounded > 0.02f)
        {
            dashFall = true;                    // saiu do chão durante o dash -> dashfall
            ChangeState(State.Fall);
            return;
        }
        if (TryClimb()) return;

        // dash jump
        if (JumpBuffered && StartJump(true)) return;

        bool end = FacingWall()
                || !dashHeld
                || stateTime > dashDuration
                || (moveX != 0 && moveX != Facing);      // apertou a direção oposta
        if (end) { ChangeState(moveX != 0 ? State.Walk : State.Idle); return; }

        vel.x = Facing * dashSpeed;
        vel.y = 0f;
    }

    // ================================================================== AirDash
    void TickAirDash()
    {
        if (IsGrounded) { ChangeState(State.Idle); return; }

        if (stateTime > 0.1f && moveX != 0 && moveX != airDashInitialDir) airDashLetGo = true;
        if (!dashHeld) airDashLetGo = true;

        if (airDashLetGo || stateTime > airDashDuration || FacingWall() || PressingTowardsWall())
        {
            ChangeState(State.Fall);            // Exit marca dashFall
            return;
        }

        // pulo durante o air dash (precisa de air jump; ExtraDashJump)
        if (JumpBuffered && TryAirJump()) return;

        vel.x = Facing * dashSpeed;
        vel.y = 0f;
    }

    // ================================================================== WallSlide
    void TickWallSlide()
    {
        if (IsGrounded) { ChangeState(State.Idle); return; }

        int reach = WallInReach();
        if (reach == 0) { wallSlideBlock = wallSlideBlockTime; ChangeState(State.Fall); return; }
        if (moveX != reach) { ChangeState(State.Fall); return; }

        if (JumpBuffered) { StartWallJump(reach); return; }
        vel.x = wallSlideSpeed * wallGrabDir;   // empurra contra a parede
        if (stateTime > wallSlideStartDelay) vel.y = -wallSlideSpeed;
    }

    // ================================================================== WallJump / DashWallJump
    void StartWallJump(int wallSide)
    {
        ConsumeJump();
        wallJumpDir = -wallSide;                // longe da parede
        dashWallJump = dashHeld;
        jumpHSpeed = dashWallJump ? dashSpeed : walkSpeed;
        ResetAscent(jumpSpeed);

        Facing = wallSide;                      // olha para a parede durante o delay
        vel = Vector2.zero;
        transform.position += new Vector3(U(2f) * wallJumpDir, U(2f), 0f);

        airDashCount = maxAirDashes;
        airJumpCount = maxAirJumps;
        if (dashWallJump) airDashCount--;            // DashWallJump._Setup -> dashjump_signal
        dashFall = false;
        jumpedSinceGround = true;
        leftGround = true;

        if (Current == State.WallJump) stateTime = 0f; else ChangeState(State.WallJump);
        stateTime = 0f;
        Jumped?.Invoke();
    }

    void TickWallJump(float dt)
    {
        bool delayDone = stateTime > wallJumpStartDelay;

        // apertar dash logo após o walljump vira DashWallJump (override_timer)
        if (!dashWallJump && stateTime < 0.25f && Time.time - lastDashPress < 0.05f)
        {
            dashWallJump = true;
            jumpHSpeed = dashSpeed;
            airDashCount--;
        }

        // encadear outro walljump
        int reach = WallInReach();
        if (reach != 0 && stateTime > 0.032f && JumpBuffered) { StartWallJump(reach); return; }

        if (!delayDone) { vel = Vector2.zero; return; }   // fica "grudado" no delay

        if (ceilingHit && vel.y > 0f) { vel.y = 0f; stoppedAscent = true; }
        if (stateTime > wallJumpMinUpwardsTime) ReleaseJumpCutsAscent();   // Jump.no_input_after_minimum_time
        Ascend(dt);
        ApplyGravity(dt);

        float moveAwayDur = dashWallJump ? dashWallJumpMoveAwayDuration : wallJumpMoveAwayDuration;
        if (stateTime < wallJumpStartDelay + moveAwayDur && !ceilingHit)
        {
            float away = dashWallJump ? dashSpeed : wallJumpMoveAwaySpeed;
            vel.x = away * wallJumpDir;
            Facing = wallJumpDir;
        }
        else
        {
            UpdateFacingFromInput();
            vel.x = moveX * jumpHSpeed;
        }

        // ar: dash / air jump / escada durante o walljump
        if (stateTime > 0.25f && AirActionsLimited()) return;

        if (stateTime > 0.05f + wallJumpStartDelay && FacingWall() && vel.y < 0f)
        { if (dashWallJump) dashFall = true; ChangeState(State.Fall); return; }
        if (vel.y < 0f) { if (dashWallJump) dashFall = true; ChangeState(State.Fall); return; }
        if (IsGrounded && vel.y <= 0.01f) ChangeState(State.Idle);
    }

    bool AirActionsLimited()
    {
        if (TryClimb()) return true;
        // ExtraDashJump: durante o (Dash)WallJump o pulo extra só vale depois de 0.25 s e encerra o walljump
        if (JumpBuffered && WallInReach() == 0 && TryAirJump()) return true;
        if (DashBuffered && airDashCount > 0 && !IsGrounded && !FacingWallWith(moveX != 0 ? moveX : Facing))
        { ChangeState(State.AirDash); return true; }
        return false;
    }

    // ================================================================== Escada (Climb)
    Ladder FindLadder(bool fromTop)
    {
        Bounds b = col.bounds;
        Vector2 center, size;
        if (!fromTop)
        {
            center = b.center;
            size = new Vector2(b.size.x * 0.3f, b.size.y * 0.8f);
        }
        else
        {
            // faixa fina logo abaixo dos pés: detecta a escada por baixo do chão de topo
            center = new Vector2(b.center.x, b.min.y - 0.05f);
            size = new Vector2(b.size.x * 0.3f, 0.1f);
        }
        Collider2D hit = Physics2D.OverlapBox(center, size, 0f, ladderMask);
        return hit ? hit.GetComponentInParent<Ladder>() : null;
    }

    bool TryClimb()
    {
        if (Current == State.Climb || Current == State.Damage) return false;

        if (moveY > 0.5f)
        {
            Ladder l = FindLadder(false);
            if (l != null && col.bounds.min.y < l.TopY - 0.05f) { BeginClimb(l); return true; }
        }
        else if (moveY < -0.5f && IsGrounded)
        {
            Ladder l = FindLadder(true);
            if (l != null) { BeginClimb(l); transform.position += Vector3.down * 0.1f; return true; }
        }
        return false;
    }

    void BeginClimb(Ladder l)
    {
        ladder = l;
        vel = Vector2.zero;
        dashFall = false;
        airDashCount = maxAirDashes;
        airJumpCount = maxAirJumps;
        jumpedSinceGround = false;
        ChangeState(State.Climb);
        SetLadderPlatformIgnored(true);
        rb.position = new Vector2(l.CenterX, rb.position.y);
    }

    void SetLadderPlatformIgnored(bool ignore)
    {
        if (ladder != null && ladder.topPlatform != null)
            Physics2D.IgnoreCollision(col, ladder.topPlatform, ignore);
    }

    void TickClimb()
    {
        if (ladder == null) { ChangeState(State.Fall); return; }

        // pular para fora da escada
        if (JumpBuffered)
        {
            ConsumeJump();
            bool pressingDown = moveY < -0.5f;
            ChangeState(State.Fall);
            if (canJumpOffLadder && !pressingDown)
            {
                jumpedSinceGround = false;
                jumpPressedAt = Time.time;
                timeSinceGrounded = 0f;
                StartJump(true);
            }
            return;
        }

        float feetY = col.bounds.min.y;

        // chegou no topo: sobe em cima da plataforma
        if (moveY > 0.5f && feetY >= ladder.TopY - 0.02f)
        {
            Ladder l = ladder;
            ChangeState(State.Idle);            // reativa colisão com a plataforma
            rb.position += new Vector2(0f, Mathf.Max(0f, l.TopY - feetY) + 0.02f);
            return;
        }

        // chegou no chão embaixo
        if (moveY < -0.5f && IsGrounded && groundCollider != ladder.topPlatform)
        {
            ChangeState(State.Idle);
            return;
        }

        // saiu da área da escada
        if (FindLadder(false) == null && feetY < ladder.TopY - 0.05f)
        {
            ChangeState(State.Fall);
            return;
        }

        vel.x = 0f;
        vel.y = Mathf.Abs(moveY) > 0.2f ? Mathf.Sign(moveY) * climbSpeed : 0f;
        rb.position = new Vector2(ladder.CenterX, rb.position.y);
        UpdateFacingFromInput();
    }

    // ================================================================== Tiro / Carga
    int GetChargeLevel()                              // Charge.get_charge_level
    {
        float k = 1f - chargeTimeReduction;
        if (chargeTime < minimumChargeTime * k) return 0;
        if (chargeTime < level3Charge * k) return 1;
        if (chargeTime < level4Charge * k) return 2;
        return upgradedCannon ? 3 : 2;
    }

    void TickShooting(float dt)
    {
        if (shootTimer > 0f) shootTimer -= dt;

        if (Current == State.Damage)
        {
            chargeTime = 0f;
            return;
        }

        // arma de chefe selecionada (WeaponSwitcher): o controller só acumula a carga
        if (shotOverride != null && shotOverride.OverrideActive)
        {
            if (fireDown) shotOverride.OnFireDown();
            if (fireHeld) chargeTime += dt;
            else if (chargeTime > 0f)
            {
                int lvl = GetChargeLevel();
                chargeTime = 0f;
                if (lvl > 0) shotOverride.OnFireRelease(lvl);
            }
            return;
        }

        if (shotPrefabs == null || shotPrefabs.Length == 0)
        {
            chargeTime = 0f;
            return;
        }

        if (fireDown && shotsAlive < maxShotsAlive) Fire(0);

        if (fireHeld)
        {
            chargeTime += dt;
        }
        else if (chargeTime > 0f)
        {
            int level = GetChargeLevel();
            chargeTime = 0f;
            if (level > 0) Fire(Mathf.Min(level, shotPrefabs.Length - 1));
        }
    }

    /// <summary>Posição de onde o tiro sai (shotPoint ou à frente do player).</summary>
    public Vector3 ShotOrigin => shotPoint ? shotPoint.position : transform.position + new Vector3(0.5f * Facing, 0f, 0f);

    /// <summary>Chamado pelo WeaponSwitcher depois de atirar: pose de braço + evento ShotFired.</summary>
    public void NotifyShot(Projectile p, int level)
    {
        shootTimer = armPointDuration;
        ShotFired?.Invoke(p, level);
    }

    void Fire(int level)
    {
        level = Mathf.Clamp(level, 0, shotPrefabs.Length - 1);
        Projectile prefab = shotPrefabs[level];
        if (prefab == null) return;

        Vector3 pos = shotPoint ? shotPoint.position : transform.position + new Vector3(0.5f * Facing, 0f, 0f);
        Projectile p = Instantiate(prefab, pos, Quaternion.identity);
        p.Launch(Facing, pixelsPerUnit);

        if (level == 0)
        {
            shotsAlive++;
            p.Destroyed += _ => shotsAlive = Mathf.Max(0, shotsAlive - 1);
        }
        shootTimer = armPointDuration;
        ShotFired?.Invoke(p, level);
    }

    // ================================================================== Dano
    public bool IsInvulnerable => Time.time < invulnerableUntil;

    // ================================================================== API de cutscene / portas
    // (Character.cutscene_deactivate, force_movement, move_x, set_x, disable_collision ... do Godot)
    public bool InputLocked { get; private set; }
    public bool ForcedMovement { get; private set; }
    public bool IsRiding { get; set; }                     // preencha se você tiver ride armor / moto

    /// <summary>stop_listening_to_inputs / cutscene_deactivate: o jogador para de reagir ao input.</summary>
    public void CutsceneDeactivate() { InputLocked = true; }
    /// <summary>start_listening_to_inputs.</summary>
    public void StartListeningToInputs() { InputLocked = false; }
    /// <summary>force_movement: pára a física/estados; só MoveX/MoveY/SetX/SetY movem o jogador.</summary>
    public void ForceMovement()
    {
        ForcedMovement = true; vel = Vector2.zero; chargeTime = 0f;
        if (Current != State.Walk) ChangeState(IsGrounded ? State.Walk : State.Fall);
    }
    /// <summary>stop_forced_movement.</summary>
    public void StopForcedMovement()
    {
        ForcedMovement = false; vel = Vector2.zero;
        ChangeState(IsGrounded ? State.Idle : State.Fall);
    }
    public void MoveX(float pixels) => SetPosition(rb.position + new Vector2(U(pixels), 0f));
    public void MoveY(float pixels) => SetPosition(rb.position + new Vector2(0f, U(pixels)));
    public void SetX(float worldX) => SetPosition(new Vector2(worldX, rb.position.y));
    public void SetY(float worldY) => SetPosition(new Vector2(rb.position.x, worldY));
    void SetPosition(Vector2 p) { rb.position = p; transform.position = p; }
    public void DisableCollision() { col.enabled = false; }
    public void EnableCollision() { col.enabled = true; }
    public void SetVerticalSpeed(float pixelsPerSecond) { vel.y = pixelsPerSecond; }
    public void SetFacing(int dir) { if (dir != 0) Facing = dir > 0 ? 1 : -1; }

    /// <summary>recover_health do Godot: só soma se a vida está abaixo do máximo (pode passar do máximo por até 'value').</summary>
    public void Heal(float value)
    {
        if (CurrentHealth <= 0f) return;
        if (CurrentHealth < maxHealth) { CurrentHealth += value; Healed?.Invoke(value); }
        if (CurrentHealth >= maxHealth) { deathProtection = 1; AtMaxHealth?.Invoke(); }   // at_max_hp -> set_death_protection
    }

    // Damage.gd "last chance": se o golpe mataria com vida > 3, sobra 1 de vida (uma vez, até encher a vida ou usar um Sub Tank cheio)
    [Header("Last chance (Damage.gd)")]
    public int deathProtection = 1;
    public float lastChanceMinHealth = 3f;
    public void SetDeathProtection(int value = 1) { deathProtection = value; }

    /// <summary>Muda os limites de pulos/dashes no ar (pernas Hermes: 0 pulos, 1 dash; Icarus: 2 e 2). airDashNow = contador atual de dashes (Godot Hermes: 2).</summary>
    public void SetAirLimits(int airJumps, int airDashes, int airDashNow = -1)
    {
        maxAirJumps = airJumps; maxAirDashes = airDashes;
        airJumpCount = airJumps;
        airDashCount = airDashNow >= 0 ? airDashNow : airDashes;
    }

    /// <summary>max_health += value (coração = 2). A barra do HUD cresce sozinha (X8Hud usa maxHealth).</summary>
    public void AddMaxHealth(float value) { maxHealth += value; }

    /// <summary>Damage.on_damage + reduce_health + _Setup do Godot.</summary>
    public void TakeDamage(float amount, Vector2 sourcePosition)
    {
        if (IsInvulnerable || CurrentHealth <= 0f || InputLocked || Current == State.Damage && !preventKnockbacks) return;   // should_be_damaged

        float actual = Mathf.Round(amount * (1f - damageReduction / 100f));
        float reduced = actual;          // valor do sinal reduced_health (o LifeSteal usa)
        if (CurrentHealth > lastChanceMinHealth && deathProtection > 0 && CurrentHealth - actual <= 0f)
        {
            reduced = CurrentHealth - 1f;
            CurrentHealth = 1f;          // activate_last_chance
            deathProtection = 0;
        }
        else CurrentHealth = Mathf.Max(0f, CurrentHealth - actual);

        invulnerableUntil = Time.time + invulnerabilityTime;
        damageDir = transform.position.x - sourcePosition.x > 0f ? 1 : -1;   // define_knockback_direction
        Damaged?.Invoke(reduced);

        if (CurrentHealth <= 0f) { Died?.Invoke(); return; }

        if (preventKnockbacks)           // corpo Icarus: sem knockback, só uma pausa curta (GameManager.pause("IcarusBody"))
        {
            StartCoroutine(IcarusHitPause());
            return;
        }
        Facing = -damageDir;
        ChangeState(State.Damage);
    }

    System.Collections.IEnumerator IcarusHitPause()
    {
        GamePause.Pause("IcarusBody");
        yield return new WaitForSecondsRealtime(0.15f);
        GamePause.Unpause("IcarusBody");
    }

    /// <summary>Mata o jogador (buraco, espinho instantâneo...): zero_health.</summary>
    public void Kill()
    {
        if (CurrentHealth <= 0f) return;
        CurrentHealth = 0f;
        Died?.Invoke();
    }

    void TickDamage(float dt)
    {
        ApplyGravity(dt);
        vel.x = damageDir * knockbackHorizontal;

        // Damage._EndCondition: tempo esgotado, ou encostou na parede E apertou a direção da parede (just pressed)
        int wall = CollidingWall();
        bool hitWall = wall != 0 && moveX == wall && prevMoveX != moveX;
        if (stateTime > damageDuration || hitWall)
        {
            vel.x = 0f;
            if (hitWall) vel.y = 0f;
            ChangeState(IsGrounded ? State.Idle : State.Fall);
        }
    }

    // ================================================================== Gizmos
    void OnDrawGizmosSelected()
    {
        var c = GetComponent<BoxCollider2D>();
        if (c == null) return;
        Bounds b = c.bounds;
        Gizmos.color = Color.green;
        Gizmos.DrawLine(new Vector2(b.min.x, b.min.y - groundCheckDistance), new Vector2(b.max.x, b.min.y - groundCheckDistance));
        Gizmos.color = Color.yellow;
        for (int i = 0; i < 3; i++)
        {
            float y = b.min.y + b.size.y * CastHeights[i];
            Gizmos.DrawLine(new Vector2(b.center.x, y), new Vector2(b.max.x + wallJumpReach, y));
            Gizmos.DrawLine(new Vector2(b.center.x, y), new Vector2(b.min.x - wallJumpReach, y));
        }
    }
}
