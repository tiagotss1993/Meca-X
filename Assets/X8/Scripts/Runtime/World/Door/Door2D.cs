using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// Porta do X8 (Objects/Door: NewDoor.tscn, NewBossDoor.tscn, VerticalBossDoor.tscn + Open/PassThrough/Close/Explode/ExplosionClose).
///
/// Sequência normal:
///   Open   : jogador entra no detector com a porta destrancada -> trava a porta, toca som, anim "opening",
///            tira o controle do jogador, avisa o jogo (door_transition_start; boss_door_open nas portas de chefe).
///   Pass   : colisão da porta some; o jogador é arrastado 20 px/s por 21 px (porta vertical: desce 42 px em 1.75 s,
///            sem colisão). A câmera faz o door translate (CameraDoorLink.OnPassing).
///   Close  : anim "closing" + som; devolve o controle (porta comum) ou dispara boss_door_closed (chefe);
///            em porta de chefe mostra o WARNING (X8HudEvents.RaiseShowWarning).
/// Explosão: moto a > 325 px/s (IDoorCrasher) ou soco da ride armor ("RideArmorPunch") destrói a porta:
///            anim "open", som, partículas por 1.5 s, screenshake 2. Em porta de chefe, o ExplosionCloser (área a 71 px)
///            fecha a porta quando o jogador chega nele (se o boss spawner estiver ativo).
///
/// Geometria (px, mesma da cena Godot; a porta espelha com transform.localScale.x = -1):
///   bloqueio 16x58 | detector de abertura 16x19 em (-11,+1.5) [vertical: 20x47 em (-13,+0.5)]
///   punch 21x26 em (-13.5,0) | bike 35x48 em (-17.5,0) | ExplosionCloser 20x288 em (71,+52)
/// Se os colliders filhos não forem atribuídos, o script cria todos no Awake (autoBuildColliders).
/// </summary>
public class Door2D : MonoBehaviour
{
    public enum Kind { Normal, Boss, VerticalBoss }
    public enum DoorState { Closed, Opening, Passing, Closing, Exploded }

    [Header("Tipo")]
    public Kind kind = Kind.Normal;
    public bool ableToOpen = true;                    // able_to_open (false = trancada até Unlock())
    public bool ableToExplode = true;                 // able_to_explode (Vertical = sempre false)
    public bool showWarningOnFinish = true;           // porta de chefe: mostra WARNING ao fechar
    public bool reopenable = false;
    public float pixelsPerUnit = 16f;

    [Header("Ligações")]
    public PlayerController2D player;                 // padrão: FindObjectOfType
    public CameraDoorLink cameraLink;                 // CameraTranslator do Godot
    public MonoBehaviour bossSpawner;                 // IBossSpawnerState (usado pelo ExplosionCloser)

    [Header("Visual (Animator do importador: estados closed/open/opening/closing)")]
    public Animator animator;
    public string stateClosed = "closed", stateOpen = "open", stateOpening = "opening", stateClosing = "closing";
    public float openingFallback = 0.95f;             // usado se não houver Animator
    public float closingFallback = 1.0f;

    [Header("Colliders (opcionais - criados automaticamente)")]
    public bool autoBuildColliders = true;
    public BoxCollider2D blocker;
    public Collider2D playerDetector, punchDetector, bikeDetector, explosionCloser;
    public LayerMask playerMask = ~0;

    [Header("Áudio")]
    public AudioClip openClip, closeClip, explosionClip;      // Door - Open / Door - Close / EXPLOSION
    [Range(0f, 1f)] public float openVolume = 0.35f;          // -9.226 dB
    [Range(0f, 1f)] public float closeVolume = 0.55f;         // -5.226 dB
    [Range(0f, 1f)] public float explosionVolume = 0.30f;     // -10.6 dB
    public Texture2D explosionTexture;                        // blue_explosion.png (grade 4x4)

    [Header("Travessia")]
    public float travelSpeed = 20f;                           // px/s
    public float travelDistance = 21f;                        // px
    public float verticalExitSpeed = 50f;                     // porta vertical: pulinho pra cima ao sair

    // ---- eventos (os mesmos sinais do NewDoor.gd)
    public event Action Open, Passing, Close, Explode, Finish;

    public DoorState State { get; private set; } = DoorState.Closed;
    public bool Exploded { get; private set; }
    public int Direction => transform.lossyScale.x >= 0f ? 1 : -1;

    AudioSource audioSrc;
    ParticleSystem particles;
    Transform closerRoot;
    bool closerFired;

    float U(float px) => px / pixelsPerUnit;

    // =====================================================================
    void Awake()
    {
        if (player == null) player = FindObjectOfType<PlayerController2D>();
        if (animator == null) animator = GetComponentInChildren<Animator>();
        audioSrc = gameObject.AddComponent<AudioSource>();
        audioSrc.playOnAwake = false;
        if (kind == Kind.VerticalBoss) ableToExplode = false;
        if (autoBuildColliders) BuildColliders();
        BuildParticles();
        SetCollider(true);
        PlayState(stateClosed);
    }

    // ---------------------------------------------------------------- Colliders
    void BuildColliders()
    {
        bool vert = kind == Kind.VerticalBoss;
        if (blocker == null)
        {
            blocker = gameObject.AddComponent<BoxCollider2D>();
            blocker.size = new Vector2(U(16), U(58));
        }
        if (playerDetector == null)
            playerDetector = MakeSensor("player_detector",
                vert ? new Vector2(-13, 0.5f) : new Vector2(-11, 1.5f),
                vert ? new Vector2(20, 47) : new Vector2(16, 19), SensorKind.Open);
        if (ableToExplode && kind != Kind.VerticalBoss)
        {
            if (punchDetector == null) punchDetector = MakeSensor("punch_detector", new Vector2(-13.5f, 0), new Vector2(21, 26), SensorKind.Punch);
            if (bikeDetector == null) bikeDetector = MakeSensor("bike_detector", new Vector2(-17.5f, 0), new Vector2(35, 48), SensorKind.Bike);
        }
        if (kind != Kind.Normal && explosionCloser == null)
            explosionCloser = MakeSensor("ExplosionCloser", new Vector2(71, 52), new Vector2(20, 288), SensorKind.Closer);
        if (explosionCloser) explosionCloser.enabled = false;     // monitoring = false até explodir
    }

    enum SensorKind { Open, Punch, Bike, Closer }

    Collider2D MakeSensor(string name, Vector2 offsetPx, Vector2 sizePx, SensorKind k)
    {
        var go = new GameObject(name);
        go.transform.SetParent(transform, false);
        go.transform.localPosition = new Vector3(U(offsetPx.x), U(offsetPx.y), 0f);
        var box = go.AddComponent<BoxCollider2D>();
        box.isTrigger = true;
        box.size = new Vector2(U(sizePx.x), U(sizePx.y));
        var rb = go.AddComponent<Rigidbody2D>();                   // trigger estático-cinemático: recebe eventos dos corpos do jogador
        rb.bodyType = RigidbodyType2D.Kinematic; rb.simulated = true;
        var s = go.AddComponent<DoorSensor>();
        s.door = this; s.kind = k;
        return box;
    }

    class DoorSensor : MonoBehaviour
    {
        public Door2D door; public SensorKind kind;
        void OnTriggerStay2D(Collider2D o)
        {
            if (kind == SensorKind.Open) door.OnOpenStay(o);
        }
        void OnTriggerEnter2D(Collider2D o)
        {
            switch (kind)
            {
                case SensorKind.Punch: if (o.name == "RideArmorPunch") door.TryExplode(); break;
                case SensorKind.Bike:  door.OnBikeEnter(o); break;
                case SensorKind.Closer: door.OnCloserEnter(o); break;
            }
        }
    }

    void SetCollider(bool on) { if (blocker) blocker.enabled = on; }

    // ---------------------------------------------------------------- Detecção
    PlayerController2D AsPlayer(Collider2D o)
    {
        var p = o.GetComponentInParent<PlayerController2D>();
        return p;
    }

    void OnOpenStay(Collider2D o)
    {
        if (State != DoorState.Closed || !ableToOpen) return;
        var p = AsPlayer(o);
        if (p == null || p.IsRiding) return;
        player = p;
        StartCoroutine(OpenSequence());
    }

    void OnBikeEnter(Collider2D o)
    {
        if (Exploded || !ableToExplode) return;
        var crasher = o.GetComponentInParent<IDoorCrasher>();
        if (crasher != null && Mathf.Abs(crasher.HorizontalSpeedPixels) > 325f)
        {
            crasher.OnDoorCrash();
            TryExplode();
        }
    }

    void OnCloserEnter(Collider2D o)
    {
        if (closerFired) return;
        var p = AsPlayer(o);
        if (p == null) return;
        closerFired = true;
        p.CutsceneDeactivate();
        StartCoroutine(CloseSequence());
    }

    // ---------------------------------------------------------------- Open
    IEnumerator OpenSequence()
    {
        State = DoorState.Opening;
        ableToOpen = false;                                       // _on_Lock
        Play(openClip, openVolume);
        player.CutsceneDeactivate();
        DoorEvents.RaiseDisableUnneededObjects();
        DoorEvents.RaiseTransitionStart();
        GamePause.Pause("Door");
        if (kind != Kind.Normal) DoorEvents.RaiseBossDoorOpen();
        Open?.Invoke();

        yield return PlayAndWait(stateOpening, openingFallback);
        SetCollider(false);
        GamePause.Unpause("Door");
        yield return PassThrough();
        yield return CloseSequence();
    }

    // ---------------------------------------------------------------- PassThrough / VerticalPassThrough
    IEnumerator PassThrough()
    {
        State = DoorState.Passing;
        Passing?.Invoke();
        if (cameraLink) cameraLink.OnPassing();

        player.ForceMovement();
        int dir = Direction;
        bool vertical = kind == Kind.VerticalBoss;
        bool moveVert = vertical || Mathf.Abs(player.transform.position.y - transform.position.y) > U(10f);
        if (moveVert) player.DisableCollision();

        float startY = player.transform.position.y;
        float finalX = transform.position.x + U(travelDistance) * dir;
        float finalY = vertical ? transform.position.y - U(42f) : 0f;          // Godot +42 (para baixo)
        float vDuration = vertical ? 1.75f : 1.5f;
        float vTarget = vertical ? finalY : startY - U(6f);                    // porta comum: desce 6 px

        float t = 0f;
        var wait = new WaitForFixedUpdate();
        while (true)
        {
            float dt = Time.fixedDeltaTime;
            t += dt;
            if (!vertical) player.MoveX(travelSpeed * dir * dt);
            if (moveVert)
            {
                float k = Mathf.Clamp01(t / vDuration);
                player.SetY(Mathf.Lerp(startY, vTarget, k));
            }
            bool done = vertical ? t > 1.75f
                                 : (dir == 1 ? player.transform.position.x > finalX : player.transform.position.x < finalX) || t > 2f;
            if (done) break;
            yield return wait;
        }

        // _Interrupt
        if (vertical)
        {
            player.SetY(finalY);
            player.EnableCollision();
            yield return new WaitForSeconds(0.02f);
            player.SetVerticalSpeed(verticalExitSpeed);
            player.SetFacing(1);
        }
        else
        {
            player.SetX(finalX);
            player.EnableCollision();
        }
    }

    // ---------------------------------------------------------------- Close
    IEnumerator CloseSequence()
    {
        State = DoorState.Closing;
        Close?.Invoke();
        if (cameraLink) cameraLink.OnClose();
        Play(closeClip, closeVolume);
        player.StopForcedMovement();
        player.CutsceneDeactivate();

        yield return PlayAndWait(stateClosing, closingFallback);

        GamePause.Unpause("Door");
        DoorEvents.RaiseCameraFollowTarget();
        DoorEvents.RaiseTransitionEnd();

        // _Interrupt do Close / BossClose
        SetCollider(true);
        player.StopForcedMovement();
        if (kind == Kind.Normal) { if (!player.IsRiding) player.StartListeningToInputs(); }
        else DoorEvents.RaiseBossDoorClosed();

        Finish?.Invoke();                                          // Close stop -> finish
        if (kind != Kind.Normal && showWarningOnFinish) X8HudEvents.RaiseShowWarning();

        State = DoorState.Closed;
        ableToOpen = reopenable;
        if (!reopenable) closerFired = true;
        PlayState(stateClosed);
    }

    // ---------------------------------------------------------------- Explode
    /// <summary>Chame também do soco da ride armor, se ele não usar o nome "RideArmorPunch".</summary>
    public void TryExplode()
    {
        if (!ableToExplode || Exploded || State == DoorState.Closing || State == DoorState.Passing) return;
        StartCoroutine(ExplodeSequence());
    }

    IEnumerator ExplodeSequence()
    {
        Exploded = true;
        State = DoorState.Exploded;
        if (punchDetector) punchDetector.enabled = false;
        SetCollider(false);
        PlayState(stateOpen);
        Play(explosionClip, explosionVolume, 1.16f);
        if (particles) particles.Play();
        DoorEvents.RaiseScreenshake(2f);
        if (kind != Kind.Normal) DoorEvents.RaiseBossDoorOpen();
        Explode?.Invoke();
        if (cameraLink) cameraLink.OnExplosion();

        // ExplosionCloser.activate: só liga se o boss spawner existir e estiver ativo
        var spawner = bossSpawner as IBossSpawnerState;
        if (explosionCloser && (spawner == null || spawner.Active)) explosionCloser.enabled = true;

        yield return new WaitForSeconds(1.5f);
        if (particles) particles.Stop();
    }

    // ---------------------------------------------------------------- API pública (UnityEvents / scripts de fase)
    public void Unlock() { ableToOpen = true; }                                   // _on_Unlock
    public void UnlockAndAllowExplode() { ableToOpen = true; ableToExplode = true; }
    public void Lock() { ableToOpen = false; ableToExplode = false; }
    public void DestroyDoor() { Destroy(gameObject); }

    // ---------------------------------------------------------------- Animação / áudio
    void PlayState(string state)
    {
        if (animator != null && !string.IsNullOrEmpty(state)) animator.Play(state, 0, 0f);
    }

    IEnumerator PlayAndWait(string state, float fallback)
    {
        if (animator == null) { yield return new WaitForSeconds(fallback); yield break; }
        animator.Play(state, 0, 0f);
        yield return null;                                         // espera o Animator entrar no estado
        float guard = 0f;
        while (guard < 5f)
        {
            var info = animator.GetCurrentAnimatorStateInfo(0);
            if (info.IsName(state) && info.normalizedTime >= 1f) break;
            guard += Time.deltaTime;
            yield return null;
        }
    }

    void Play(AudioClip c, float vol, float pitch = 1f)
    {
        if (c == null) return;
        audioSrc.pitch = pitch;
        audioSrc.PlayOneShot(c, vol);
    }

    // ---------------------------------------------------------------- Partículas da explosão
    void BuildParticles()
    {
        if (explosionTexture == null) return;
        explosionTexture.filterMode = FilterMode.Point;
        var go = new GameObject("Explosion Particles");
        go.transform.SetParent(transform, false);
        particles = go.AddComponent<ParticleSystem>();
        var main = particles.main;
        main.loop = true; main.playOnAwake = false;
        main.duration = 2f;
        main.startLifetime = 2f;
        main.startSpeed = 0f;
        main.startSize = U(48f);
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        var em = particles.emission; em.rateOverTime = 7.5f;                       // 15 partículas / 2 s
        var shape = particles.shape; shape.shapeType = ParticleSystemShapeType.Circle; shape.radius = U(16f);
        var tsa = particles.textureSheetAnimation;
        tsa.enabled = true; tsa.numTilesX = 4; tsa.numTilesY = 4;
        tsa.animation = ParticleSystemAnimationType.WholeSheet;
        tsa.cycleCount = 1;
        tsa.frameOverTime = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
            new Keyframe(0f, 0f, 3f, 3f), new Keyframe(1f, 1f, 0f, 0f)));          // anim_speed_curve: rápido no início
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.sortingOrder = 5;
        var mat = new Material(Shader.Find("Sprites/Default")) { mainTexture = explosionTexture };
        r.material = mat;
        go.transform.localPosition = Vector3.zero;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireCube(transform.position + new Vector3(U(-11) * Direction, U(1.5f)), new Vector3(U(16), U(19)));
    }
}
