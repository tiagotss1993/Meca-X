using UnityEngine;

/// <summary>
/// Liga o PlayerController2D ao Animator criado pelo AsepriteJsonImporter.
/// Os nomes dos estados do Animator são os mesmos nomes das animações do Godot (tags do Aseprite):
///   idle, walk_start, walk, jump, fall, dash, airdash, slide (wall slide), walljump,
///   stairs_start / stairs / stairs_end (escada), damage, recover (pouso).
///
/// Camada de tiro: no Godot o personagem troca o SpriteFrames (x.res -> x_leftarm.res) enquanto atira,
/// mantendo a mesma animação e frame. Aqui: arraste o controller do x_leftarm em "shootingController".
///
/// Pode ficar no mesmo objeto do PlayerController2D. O Animator deve estar no objeto com o SpriteRenderer
/// (ou use o caminho em "Caminho do SpriteRenderer" na janela do importador).
/// </summary>
[RequireComponent(typeof(Animator))]
public class PlayerAnimationBridge : MonoBehaviour
{
    public PlayerController2D player;
    public RuntimeAnimatorController normalController;     // x_Unity/x.controller
    public RuntimeAnimatorController shootingController;   // x_leftarm_Unity/x_leftarm.controller (opcional)

    [Header("Nomes dos estados (tags do Aseprite)")]
    public string idle = "idle";
    public string walkStart = "walk_start";
    public string walk = "walk";
    public string jump = "jump";
    public string fall = "fall";
    public string dash = "dash";
    public string airDash = "airdash";
    public string wallSlide = "slide";
    public string wallJump = "walljump";
    public string climbStart = "stairs_start";
    public string climb = "stairs";
    public string damage = "damage";
    public string land = "recover";

    public string dashJump = "dashjump";
    public string airJump = "airjump";
    public string dashWallJump = "dashwalljump";
    public string climbEnd = "stairs_end";
    public string death = "death";


    Animator animator;
    Rigidbody2D rb;
    string currentName = "";
    bool usingShootingLayer;
    bool landing;

    bool climbEnding;
    string afterClimbState;

    void Awake()
    {
        animator = GetComponent<Animator>();
        rb = player ? player.GetComponent<Rigidbody2D>() : GetComponentInParent<Rigidbody2D>();
        if (normalController) animator.runtimeAnimatorController = normalController;
    }

    void OnEnable()
    {
        if (!player) return;
        player.StateChanged += OnStateChanged;
        player.Landed += OnLanded;
    }

    void OnDisable()
    {
        if (!player) return;
        player.StateChanged -= OnStateChanged;
        player.Landed -= OnLanded;
    }

    void OnStateChanged(PlayerController2D.State from, PlayerController2D.State to)
    {
        if (Overridden) return;                            // intro/finish/cutscene estão no comando

        if (from == PlayerController2D.State.Climb && to != PlayerController2D.State.Climb)
        {
            afterClimbState =
                to == PlayerController2D.State.Idle ? idle : fall;

            int hash = Animator.StringToHash(climbEnd);

            if (animator.HasState(0, hash))
            {
                climbEnding = true;
                Play(climbEnd);
                return;
            }

            climbEnding = false;
            Play(afterClimbState);
            return;
        }


        landing = false;
        switch (to)
        {
            case PlayerController2D.State.Idle:
                if (from == PlayerController2D.State.Fall || from == PlayerController2D.State.Jump) PlayLanding();
                else Play(idle);
                break;
            case PlayerController2D.State.Walk:
                Play(from == PlayerController2D.State.Idle ? walkStart : walk);
                break;
            case PlayerController2D.State.Jump: 
                Play(jump); 
                break;
            case PlayerController2D.State.Fall: Play(fall); break;
            case PlayerController2D.State.Dash: Play(dash); break;
            case PlayerController2D.State.AirDash: 
                Play(dash/*airDash*/); 
                break;
            case PlayerController2D.State.WallSlide: Play(wallSlide); break;
            case PlayerController2D.State.WallJump: Play(wallJump); break;
            case PlayerController2D.State.Climb: Play(climbStart); break;
            case PlayerController2D.State.Damage: Play(damage); break;


            case PlayerController2D.State.DashJump:
                Play(dashJump);
                break;

            case PlayerController2D.State.AirJump:
                Play(jump/*airJump*/);
                break;

            case PlayerController2D.State.DashWallJump:
                Play(dashWallJump);
                break;

            case PlayerController2D.State.Dead:
                Play(death);
                break;
        }
    }

    void OnLanded() { /* o pouso é tratado na troca para Idle/Walk */ }

    void PlayLanding()
    {
        landing = true;
        Play(land);
    }

    void LateUpdate()
    {
        if (!player || Overridden) return;
        UpdateShootingLayer();

        var info = animator.GetCurrentAnimatorStateInfo(0);
        bool finished = !animator.IsInTransition(0) && info.normalizedTime >= 1f;

        if (climbEnding)
        {
            if (finished)
            {
                climbEnding = false;
                Play(afterClimbState);
            }

            return;
        }

        switch (player.Current)
        {
            case PlayerController2D.State.Walk:
                if (currentName == walkStart && finished) Play(walk);
                break;
            case PlayerController2D.State.Idle:
                if (landing && finished) { landing = false; Play(idle); }
                break;
            case PlayerController2D.State.Climb:
                if (currentName == climbStart && finished) Play(climb);
                // anima a escada só enquanto se move
                animator.speed = Mathf.Abs(VerticalSpeed()) > 0.01f ? 1f : 0f;
                break;
        }
        if (player.Current != PlayerController2D.State.Climb && animator.speed == 0f) animator.speed = 1f;
    }

    float VerticalSpeed()
    {
        if (!rb) return 0f;
#if UNITY_6000_0_OR_NEWER
        return rb.linearVelocity.y;
#else
        return rb.velocity.y;
#endif
    }

    // Troca o conjunto de sprites (normal <-> braço apontando) mantendo animação e frame
    void UpdateShootingLayer()
    {
        if (!shootingController || !normalController) return;
        bool wantShooting = player.IsShooting;
        if (wantShooting == usingShootingLayer) return;
        usingShootingLayer = wantShooting;

        var info = animator.GetCurrentAnimatorStateInfo(0);
        int hash = info.shortNameHash;
        float time = info.normalizedTime;
        animator.runtimeAnimatorController = wantShooting ? shootingController : normalController;
        animator.Play(hash, 0, time);
        animator.Update(0f);
    }

    // ================================================================== Controle externo (beam, victory, cutscenes)
    /// <summary>Enquanto true, a ponte NÃO muda animações sozinha. Use PlayOverride para tocar a animação desejada.</summary>
    public bool Overridden { get; private set; }

    /// <summary>Liga/desliga o controle externo. Ao desligar volta ao idle/fall.</summary>
    public void SetOverride(bool on)
    {
        Overridden = on;
        animator.speed = 1f;
        if (!on)
        {
            currentName = ""; landing = false;
            Play(player && !player.IsGrounded ? fall : idle);
        }
    }

    /// <summary>Toca uma tag uma vez (ou de trás para frente). Retorna a duração do clip em segundos (0 se desconhecida).</summary>
    public float PlayOverride(string state, bool backwards = false)
    {
        Overridden = true;
        int hash = Animator.StringToHash(state);
        if (!animator.HasState(0, hash)) return 0f;
        currentName = state;
        animator.speed = backwards ? -1f : 1f;
        animator.Play(hash, 0, backwards ? 1f : 0f);
        return ClipLength(state);
    }

    public float ClipLength(string state)
    {
        var c = animator.runtimeAnimatorController;
        if (c == null) return 0f;
        foreach (var clip in c.animationClips) if (clip != null && clip.name == state) return clip.length;
        return 0f;
    }

    void Play(string stateName)
    {
        if (string.IsNullOrEmpty(stateName)) return;
        int hash = Animator.StringToHash(stateName);
        if (!animator.HasState(0, hash)) return;          // tag inexistente neste sheet: ignora
        currentName = stateName;
        animator.speed = 1f;
        animator.Play(hash, 0, 0f);
    }
}
