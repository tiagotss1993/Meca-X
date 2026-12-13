using UnityEngine;

/// <summary>
/// Efeitos visuais do X (portados de Player.tscn / Dash.gd / Charge.gd):
///  - Poeira do dash e do air dash: sprite 3x2 a 24 fps, uma vez, atrás do personagem (dash.png).
///  - Fumaça do dash: partículas enquanto está em Dash (smoke.png, grade 3x3, 11 partículas, 0,75 s).
///  - Fumaça do wall slide: 6 partículas, 0,55 s, depois de 0,16 s deslizando.
///  - Partículas de carga do tiro: nível 1 azul (charge_1.png), nível 2 amarelo (charge_2.png), nível 3 branco.
///    Níveis = PlayerController2D.ChargeLevel (0,5 s / 1,75 s / 2,75 s).
///
/// Coloque no mesmo objeto do PlayerController2D e arraste as texturas (vêm no pacote de efeitos).
/// Tudo é criado por código; não precisa de prefab.
/// </summary>
public class PlayerEffects : MonoBehaviour
{
    public PlayerController2D player;
    public SpriteRenderer bodyRenderer;               // opcional: piscar durante a carga

    [Header("Texturas (pacote Effects)")]
    public Texture2D dashDust;                        // dash.png      (3x2)
    public Texture2D smoke;                           // smoke.png     (3x3)
    public Texture2D charge1;                         // charge_1.png  (4x4)
    public Texture2D charge2;                         // charge_2.png  (4x4)

    [Header("Poeira do dash")]
    public Vector2 dustOffsetPixels = new Vector2(-22f, 0f);
    public float dustFps = 24f;

    [Header("Fumaça")]
    public Vector2 dashSmokeOffsetPixels = new Vector2(-10f, -18f);        // Godot: (-10, +18) com y para baixo
    public Vector2 wallSlideSmokeOffsetPixels = new Vector2(-14f, -11f);
    [Tooltip("Multiplica a subida da fumaça do dash (original: linear_accel 155 px/s²).")]
    public float dashSmokeRise = 1f;

    [Header("Carga")]
    public Vector2 chargeOffsetPixels = new Vector2(0f, -4f);
    public float chargeFps = 53.3f;                   // 16 frames em 0,3 s
    public Color chargingColor = new Color(0.470588f, 0.847059f, 0.941176f, 1f);
    public Color chargedColor = new Color(1f, 0.94902f, 0.529412f, 1f);
    public Color superColor = Color.white;
    public bool flashBodyWhileCharging = true;
    [Range(0f, 1f)] public float flashStrength = 0.4f;

    [Header("Ordem de desenho")]
    public int effectsSortingOrder = 10;

    float ppu;
    ParticleSystem dashSmoke, wallSmoke;
    SpriteRenderer chargeRenderer;
    Sprite[] charge1Frames, charge2Frames;
    float chargeTime;
    float wallSlideTimer;
    Color bodyOriginal = Color.white;

    void Awake()
    {
        if (player == null) player = GetComponent<PlayerController2D>();
        ppu = player != null ? player.pixelsPerUnit : 16f;
        if (bodyRenderer) bodyOriginal = bodyRenderer.color;

        if (smoke)
        {
            dashSmoke = BuildSmoke("DashSmoke", dashSmokeOffsetPixels, 0.75f, 11, Vector2.zero, 155f * dashSmokeRise, true);
            wallSmoke = BuildSmoke("WallSlideSmoke", wallSlideSmokeOffsetPixels, 0.55f, 6, new Vector2(3f, 1f), 0f, false);
        }

        if (charge1 && charge2)
        {
            charge1Frames = GridSpriteAnimator.Slice(charge1, 4, 4, ppu);
            charge2Frames = GridSpriteAnimator.Slice(charge2, 4, 4, ppu);
            var go = new GameObject("ChargeVFX");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(chargeOffsetPixels.x / ppu, chargeOffsetPixels.y / ppu, 0f);
            chargeRenderer = go.AddComponent<SpriteRenderer>();
            chargeRenderer.sortingOrder = effectsSortingOrder + 4;
            chargeRenderer.enabled = false;
        }
    }

    void OnEnable()  { if (player) player.StateChanged += OnStateChanged; }
    void OnDisable() { if (player) player.StateChanged -= OnStateChanged; }

    // ---------------------------------------------------------------- estados
    void OnStateChanged(PlayerController2D.State from, PlayerController2D.State to)
    {
        if (from == PlayerController2D.State.Dash && dashSmoke) dashSmoke.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        if (from == PlayerController2D.State.WallSlide && wallSmoke) wallSmoke.Stop(true, ParticleSystemStopBehavior.StopEmitting);

        if (to == PlayerController2D.State.Dash || to == PlayerController2D.State.AirDash)
        {
            SpawnDust();
            if (to == PlayerController2D.State.Dash && dashSmoke) { Place(dashSmoke, dashSmokeOffsetPixels); dashSmoke.Play(); }
        }
        if (to == PlayerController2D.State.WallSlide) wallSlideTimer = 0f;
    }

    void SpawnDust()
    {
        if (!dashDust) return;
        int dir = player.Facing;
        Vector3 pos = transform.position + new Vector3(dustOffsetPixels.x * dir / ppu, dustOffsetPixels.y / ppu, 0f);
        GridSpriteAnimator.Create(dashDust, 3, 2, dustFps, false, ppu, pos, effectsSortingOrder + 35, dir);
    }

    // As partículas ficam em espaço do mundo; só a posição de emissão acompanha o personagem (e vira com ele)
    void Place(ParticleSystem ps, Vector2 offsetPixels)
    {
        ps.transform.localPosition = new Vector3(offsetPixels.x * player.Facing / ppu, offsetPixels.y / ppu, 0f);
    }

    void LateUpdate()
    {
        if (player == null) return;

        if (dashSmoke && dashSmoke.isEmitting) Place(dashSmoke, dashSmokeOffsetPixels);

        // wall slide: a fumaça começa depois do delay de 0,16 s
        if (wallSmoke)
        {
            if (player.Current == PlayerController2D.State.WallSlide)
            {
                wallSlideTimer += Time.deltaTime;
                if (wallSlideTimer > 0.16f)
                {
                    Place(wallSmoke, wallSlideSmokeOffsetPixels);
                    if (!wallSmoke.isEmitting) wallSmoke.Play();
                }
            }
        }

        UpdateCharge();
    }

    // ---------------------------------------------------------------- carga
    void UpdateCharge()
    {
        int level = player.ChargeLevel;                 // 0 = sem carga, 1/2/3
        bool on = level > 0 && chargeRenderer != null;

        if (chargeRenderer)
        {
            chargeRenderer.enabled = on;
            if (on)
            {
                chargeTime += Time.deltaTime * chargeFps;
                Sprite[] set = level == 1 ? charge1Frames : charge2Frames;
                chargeRenderer.sprite = set[(int)chargeTime % set.Length];
                chargeRenderer.color = level == 1 ? chargingColor : level == 2 ? chargedColor : superColor;
            }
            else chargeTime = 0f;
        }

        if (bodyRenderer && flashBodyWhileCharging)
        {
            if (on)
            {
                Color c = level == 1 ? chargingColor : level == 2 ? chargedColor : superColor;
                bool bright = ((int)(Time.time * 16f)) % 2 == 0;
                bodyRenderer.color = bright ? Color.Lerp(bodyOriginal, c, flashStrength) : bodyOriginal;
            }
            else bodyRenderer.color = bodyOriginal;
        }
    }

    // ---------------------------------------------------------------- partículas de fumaça
    ParticleSystem BuildSmoke(string goName, Vector2 offsetPixels, float lifetime, int amount, Vector2 boxPixels, float accelPixels, bool accelerating)
    {
        var go = new GameObject(goName);
        go.transform.SetParent(transform, false);
        go.transform.localPosition = new Vector3(offsetPixels.x / ppu, offsetPixels.y / ppu, 0f);

        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.playOnAwake = false;
        main.loop = true;
        main.duration = 1f;
        main.startLifetime = lifetime;
        main.startSpeed = 1f / ppu;                                   // initial_velocity = 1 px/s
        main.startSize = (smoke.width / 3f) / ppu;                    // célula 3x3 da smoke.png
        main.simulationSpace = ParticleSystemSimulationSpace.World;   // local_coords = false
        main.maxParticles = amount * 2;

        var emission = ps.emission;
        emission.rateOverTime = amount / lifetime;

        var shape = ps.shape;
        if (boxPixels == Vector2.zero)
        {
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.01f / ppu;
        }
        else
        {
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(boxPixels.x * 2f / ppu, boxPixels.y * 2f / ppu, 0f);
        }

        if (accelPixels > 0f)
        {
            var force = ps.forceOverLifetime;
            force.enabled = true;
            force.space = ParticleSystemSimulationSpace.World;
            force.x = 0f;
            force.y = accelPixels / ppu;                              // sobe
            force.z = 0f;
        }

        // anima a grade 3x3 uma vez durante a vida da partícula; no dash a velocidade da animação cresce (anim_speed_curve)
        var sheet = ps.textureSheetAnimation;
        sheet.enabled = true;
        sheet.mode = ParticleSystemAnimationMode.Grid;
        sheet.numTilesX = 3;
        sheet.numTilesY = 3;
        sheet.animation = ParticleSystemAnimationType.WholeSheet;
        sheet.cycleCount = 1;
        var curve = accelerating
            ? new AnimationCurve(new Keyframe(0f, 0f, 0f, 0f), new Keyframe(1f, 1f, 2f, 2f))   // t²
            : AnimationCurve.Linear(0f, 0f, 1f, 1f);
        sheet.frameOverTime = new ParticleSystem.MinMaxCurve(1f, curve);

        var r = go.GetComponent<ParticleSystemRenderer>();
        r.sortingOrder = effectsSortingOrder;
        var mat = new Material(Shader.Find("Sprites/Default")) { mainTexture = smoke };
        smoke.filterMode = FilterMode.Point;
        r.material = mat;
        return ps;
    }
}
