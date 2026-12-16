using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// HUD completo do X8 (Levels/HUD.gd + Hud.tscn + BossBar/WeaponBar/SpecialBar/RidearmorBar/BarFader).
/// Monta tudo por código num Canvas de 398x224 px (resolução do jogo original). Basta:
///   1. Criar um GameObject vazio "HUD" e adicionar este componente.
///   2. Arrastar as texturas (pasta HUD/ e Textures/ do pacote) para os campos.
///   3. Arrastar o PlayerController2D e a câmera.
/// Marque as texturas como Sprite/Texture 2D, Filter Mode = Point, Compression = None.
/// As posições abaixo são as mesmas do Hud.tscn (origem no canto superior esquerdo, y para baixo).
/// </summary>
public class X8Hud : MonoBehaviour
{
    public enum BossBarStyle { Boss, Lumine, Mystery, Secret, Secret2, Sigma }

    [Header("Referências")]
    public PlayerController2D player;
    public Camera cam;                                  // padrão: Camera.main
    public float pixelsPerUnit = 16f;                   // o mesmo do player/câmera
    public Func<string> currentArmorSet;                // retorna "hermes", "icarus" ou "none" (Player.is_full_armor)
    public Func<float> rideHealth;                      // vida da montaria (0 = sem montaria). Bike: max 32, ride armor: max 32

    [Header("Texturas (pasta HUD/)")]
    public Sprite barX;                              // X_bar.png
    public Sprite barBike;                           // R_bar.png   (Ride Bar)
    public Sprite barRideArmor;                      // R2_bar.png
    public Sprite barWeapon;                         // Weapon_bar.png
    public Texture2D hpFill;                            // hp_fill.png (6x63)
    [Header("Variações da barra do chefe")]
    public Sprite barBoss;                           // Boss_bar.png
    public Sprite barLumine, barMystery, barSecret, barSecret2, barSigma;
    [Header("Barra especial (pasta Textures/)")]
    public Texture2D specialBar, specialFillHermes, specialFillIcarus, specialBlink;

    [Header("Áudio")]
    public AudioClip bossFillClip;                      // 12 - MMX - X Life Gain
    [Range(0f, 1f)] public float bossFillVolume = 0.126f;   // -18 dB

    [Header("Intro (READY / WARNING)")]
    public Texture2D introSheet;                        // intro.png
    public AudioClip alertClip;                         // 38 - MMX - Alert 2

    [Header("Debug")]
    public bool showDebug = false;                      // cronômetro + texto de versão
    public string versionText = "X8FC Unity port";
    public Font font;                                   // opcional; padrão: fonte embutida

    // ---- eventos públicos
    public event Action FadeOutFinished;                // GameManager.finished_fade_out()
    public X8IntroText Intro { get; private set; }

    // ---- elementos
    RectTransform playerBar, rideBar, rideArmorBar, bossBar, weaponBar, specialRoot;
    Image playerFill, healableFill, rideFill, rideArmorFill, bossFill, weaponFill, weaponIcon;
    Image bossFrame, playerFrame, weaponFrame;
    Image hermesFill, icarusFill, hermesBlink, icarusBlink, specialFrame;
    Image blackScreen, whiteScreen;
    Text chronometer, versionLabel;
    CanvasGroup playerGroup, rideGroup, rideArmorGroup, bossGroup;
    AudioSource audioSrc;
    Material flashMat;                                  // material do "Flash" do X
    Material bossFlashMat;

    // ---- estado
    float healable;
    float lastMaxHealth = -1f;
    float playerFlashTimer;
    bool bossFilled; int bossFilling; float bossFillTimer;
    IBossHealth boss;
    Coroutine bossBlinkRoutine;
    X8HudWeapon weapon;
    ISpecialWeapon hermesWeapon, icarusWeapon;
    float specialBlinkTimer;
    bool fadeOut, fadeToWhite, fadeFinishedSent;
    float fadeAlpha = 1.4f;
    float chronoTime; bool chronometering = true;
    Coroutine focusRoutine;
    float playerFadeTarget = 1f, bossFadeTarget = 1f;
    Color barTint = Color.white;

    // =====================================================================
    // Montagem
    // =====================================================================
    void Awake()
    {
        if (cam == null) cam = Camera.main;
        BuildCanvas();
    }

    void OnEnable()
    {
        X8HudEvents.BossHealthAppear += SetupBossHealth;
        X8HudEvents.BossHealthHide += HideBossHp;
        X8HudEvents.SetBossBar += SetBossBarStyle;
        X8HudEvents.HealableAmount += OnHealableAmount;
        X8HudEvents.DisabledLifesteal += HideHealableAmount;
        X8HudEvents.FadeOut += StartFadeOut;
        X8HudEvents.FinalFadeOut += StartFinalFadeOut;
        X8HudEvents.NewCameraFocus += ChangeCameraFocus;
        X8HudEvents.RidearmorActivate += RidearmorMoveIn;
        X8HudEvents.RidearmorDeactivate += RidearmorMoveOut;
        X8HudEvents.ChangedWeapon += DisplayWeapon;
        X8HudEvents.SpecialActivated += ActivateSpecial;
        X8HudEvents.SpecialDeactivated += DeactivateSpecial;
        X8HudEvents.Collected += HideOrShowSpecial;
    }

    void OnDisable()
    {
        X8HudEvents.BossHealthAppear -= SetupBossHealth;
        X8HudEvents.BossHealthHide -= HideBossHp;
        X8HudEvents.SetBossBar -= SetBossBarStyle;
        X8HudEvents.HealableAmount -= OnHealableAmount;
        X8HudEvents.DisabledLifesteal -= HideHealableAmount;
        X8HudEvents.FadeOut -= StartFadeOut;
        X8HudEvents.FinalFadeOut -= StartFinalFadeOut;
        X8HudEvents.NewCameraFocus -= ChangeCameraFocus;
        X8HudEvents.RidearmorActivate -= RidearmorMoveIn;
        X8HudEvents.RidearmorDeactivate -= RidearmorMoveOut;
        X8HudEvents.ChangedWeapon -= DisplayWeapon;
        X8HudEvents.SpecialActivated -= ActivateSpecial;
        X8HudEvents.SpecialDeactivated -= DeactivateSpecial;
        X8HudEvents.Collected -= HideOrShowSpecial;
    }

    static Sprite MakeSprite(Texture2D t, Vector4 border)   // border = (esq, baixo, dir, cima)
    {
        if (t == null) return null;
        t.filterMode = FilterMode.Point;
        return Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f), 1f, 0,
                             SpriteMeshType.FullRect, border);
    }

    static readonly Vector4 BarBorder = new Vector4(0, 17, 0, 4);   // patch_margin_top 4, bottom 17

    // RectTransform ancorado no canto sup. esquerdo; (x,y) em pixels Godot (y para baixo)
    static RectTransform TL(Transform parent, string name, float x, float y, float w, float h)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0, 1);
        rt.anchoredPosition = new Vector2(x, -y);
        rt.sizeDelta = new Vector2(w, h);
        return rt;
    }

    // RectTransform ancorado na borda INFERIOR esquerda do pai; (x, yAcima) = distância acima da base
    static RectTransform BL(Transform parent, string name, float x, float yAcima, float w, float h)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0, 0);
        rt.anchoredPosition = new Vector2(x, yAcima);
        rt.sizeDelta = new Vector2(w, h);
        return rt;
    }

    static Image Img(RectTransform rt, Sprite sprite, Image.Type type = Image.Type.Simple)
    {
        var im = rt.gameObject.AddComponent<Image>();
        im.sprite = sprite; im.type = type; im.raycastTarget = false;
        return im;
    }

    static Image Fill(RectTransform rt, Sprite sprite)       // TextureProgress fill_mode = 3 (de baixo p/ cima)
    {
        var im = Img(rt, sprite, Image.Type.Filled);
        im.fillMethod = Image.FillMethod.Vertical;
        im.fillOrigin = (int)Image.OriginVertical.Bottom;
        im.fillAmount = 1f;
        return im;
    }

    void BuildCanvas()
    {
        var canvasGo = new GameObject("HUD Canvas");
        canvasGo.transform.SetParent(transform, false);
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;
        canvas.referencePixelsPerUnit = 1f;
        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(398, 224);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
        scaler.referencePixelsPerUnit = 1f;      // sprites criados com PPU 1: bordas do 9-slice ficam em pixels reais
        var root = canvasGo.GetComponent<RectTransform>();

        var flashShader = Shader.Find("X8/HudFlash");
        if (flashShader != null)
        {
            flashMat = new Material(flashShader);
            bossFlashMat = new Material(flashShader);
        }

        // ---------------- X Bar (8,56) 14x52 ; cresce para cima com a vida máxima
        playerBar = TL(root, "X Bar", 8, 56, 14, 52);
        playerFrame = Img(playerBar, barX/*MakeSprite(barX, BarBorder)*/, Image.Type.Sliced);
        playerFrame.material = flashMat;
        playerGroup = playerBar.gameObject.AddComponent<CanvasGroup>();

        healableFill = Fill(BL(playerBar, "healable", 4, 17, 6, 63), MakeSprite(hpFill, Vector4.zero));
        healableFill.color = new Color(0.737f, 0.094f, 0.094f);
        healableFill.fillAmount = 0f;
        playerFill = Fill(BL(playerBar, "hp", 4, 17, 6, 63), MakeSprite(hpFill, Vector4.zero));

        // WeaponBar (filho do X Bar): left 15, 76 de altura, 14 de largura
        weaponBar = BL(playerBar, "WeaponBar", 15, 0, 14, 76);
        weaponFrame = Img(weaponBar, barWeapon/*MakeSprite(barWeapon, BarBorder)*/, Image.Type.Sliced);
        weaponFill = Fill(BL(weaponBar, "ammo", 4, 17, 6, 63), MakeSprite(hpFill, Vector4.zero));
        weaponIcon = Img(BL(playerBar, "WeaponIcon", 17, 4, 10, 10), null);   // ícone 10x10 acima da base
        weaponBar.gameObject.SetActive(false);
        weaponIcon.gameObject.SetActive(false);

        // SpecialBar (filho do X Bar): left -10, 10x54, base 1px abaixo
        specialRoot = BL(playerBar, "SpecialBar", -10, -1, 10, 54);
        specialFrame = Img(specialRoot, MakeSprite(specialBar, new Vector4(0, 6, 0, 6)), Image.Type.Sliced);
        hermesFill = Fill(TL(specialRoot, "hermes_fill", 8, 5, 2, 43), MakeSprite(specialFillHermes, Vector4.zero));
        icarusFill = Fill(TL(specialRoot, "icarus_fill", 8, 5, 2, 43), MakeSprite(specialFillIcarus, Vector4.zero));
        hermesBlink = Fill(TL(hermesFill.rectTransform, "blink", -8, -5, 10, 54), MakeSprite(specialBlink, Vector4.zero));
        icarusBlink = Fill(TL(icarusFill.rectTransform, "blink", -8, -5, 10, 54), MakeSprite(specialBlink, Vector4.zero));
        specialRoot.gameObject.SetActive(false);
        hermesBlink.gameObject.SetActive(false);
        icarusBlink.gameObject.SetActive(false);

        // ---------------- Ride Bar (bike) e RideArmor Bar: começam fora da tela (x = -14)
        rideBar = TL(root, "Ride Bar", -14, 56, 14, 52);
        Img(rideBar, barBike/*MakeSprite(barBike, BarBorder)*/, Image.Type.Sliced);
        rideFill = Fill(BL(rideBar, "hp", 4, 17, 6, 63), MakeSprite(hpFill, Vector4.zero));
        rideGroup = rideBar.gameObject.AddComponent<CanvasGroup>();

        rideArmorBar = TL(root, "RideArmor Bar", -14, 24, 14, 84);
        Img(rideArmorBar, barRideArmor/*MakeSprite(barRideArmor, BarBorder)*/, Image.Type.Sliced);
        rideArmorFill = Fill(BL(rideArmorBar, "hp", 4, 17, 6, 63), MakeSprite(hpFill, Vector4.zero));
        rideArmorGroup = rideArmorBar.gameObject.AddComponent<CanvasGroup>();
        rideArmorBar.gameObject.SetActive(false);

        // ---------------- Boss Bar (377,24) 14x84
        bossBar = TL(root, "Boss Bar", 377, 24, 14, 84);
        bossFrame = Img(bossBar, barBoss/*MakeSprite(barBoss, BarBorder)*/, Image.Type.Sliced);
        bossFrame.material = bossFlashMat;
        var bossFillRt = TL(bossBar, "hp", 4, 4, 6, 63);
        bossFill = Fill(bossFillRt, MakeSprite(hpFill, Vector4.zero));
        bossGroup = bossBar.gameObject.AddComponent<CanvasGroup>();
        bossBar.gameObject.SetActive(false);

        // ---------------- Texto READY / WARNING (centro da tela)
        var introRt = new GameObject("Ready Warning Text", typeof(RectTransform)).GetComponent<RectTransform>();
        introRt.SetParent(root, false);
        introRt.anchorMin = introRt.anchorMax = introRt.pivot = new Vector2(0.5f, 0.5f);
        introRt.sizeDelta = new Vector2(64, 16);
        introRt.gameObject.AddComponent<Image>();
        Intro = introRt.gameObject.AddComponent<X8IntroText>();
        Intro.Setup(introSheet, alertClip);

        // ---------------- Fades de tela (por cima de tudo)
        whiteScreen = FullScreen(root, "WhiteScreen", Color.white);
        whiteScreen.gameObject.SetActive(false);
        blackScreen = FullScreen(root, "BlackScreen", new Color(0, 0, 0, 1f));

        // ---------------- Debug: versão e cronômetro
        var f = font != null ? font : DefaultFont();
        versionLabel = MakeText(root, "Rec Info", 88, 204, 252, 20, f, TextAnchor.UpperLeft);
        chronometer = MakeText(root, "Chronometer", 347, 211, 50, 12, f, TextAnchor.UpperRight);
        versionLabel.text = versionText;
        versionLabel.gameObject.SetActive(showDebug);
        chronometer.gameObject.SetActive(showDebug);

        audioSrc = gameObject.AddComponent<AudioSource>();
        audioSrc.playOnAwake = false;
    }

    static Image FullScreen(RectTransform parent, string name, Color c)
    {
        var rt = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        var im = rt.gameObject.AddComponent<Image>();
        im.color = c; im.raycastTarget = false;
        return im;
    }

    static Font DefaultFont()
    {
        try { return Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); }
        catch { return Resources.GetBuiltinResource<Font>("Arial.ttf"); }
    }

    static Text MakeText(RectTransform parent, string name, float x, float y, float w, float h, Font f, TextAnchor a)
    {
        var rt = TL(parent, name, x, y, w, h);
        var t = rt.gameObject.AddComponent<Text>();
        t.font = f; t.fontSize = 8; t.alignment = a; t.raycastTarget = false;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.color = new Color(1, 1, 1, 0.78f);
        return t;
    }

    // =====================================================================
    // Loop principal  (HUD.gd::_process)
    // =====================================================================
    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        ProcessFade(dt);
        ProcessPlayerBarSize();
        ProcessPlayerFlash(dt);
        ProcessBars(dt);
        ProcessWeaponBar();
        ProcessSpecialBar(dt);
        ProcessBarFaders(dt);

        if (showDebug != chronometer.gameObject.activeSelf)
        {
            chronometer.gameObject.SetActive(showDebug);
            versionLabel.gameObject.SetActive(showDebug);
        }
        if (chronometering) chronoTime += dt;
        if (showDebug) chronometer.text = ReadableTime(chronoTime);
    }

    public void StopChronometer() => chronometering = false;   // beat_seraph_lumine

    static string ReadableTime(float t)                         // Tools.get_readable_time -> MM:SS.cc
    {
        int minutes = (int)(t / 60f) % 60;
        int seconds = (int)(t % 60f);
        int cs = (int)((t - Mathf.Floor(t)) * 100f);
        return $"{minutes:00}:{seconds:00}.{cs:00}";
    }

    // ---------------------------------------------------------------- Vida do X
    void ProcessBars(float dt)
    {
        if (player != null)
        {
            float health = player.CurrentHealth;
            playerFill.color = (health > player.maxHealth ? new Color(0f, 0.749f, 1f) : Color.white) * barTint;   // deepskyblue
            playerFill.fillAmount = Mathf.Clamp(health, 0f, player.maxHealth) / 32f;
            if (health <= 0f) HideHealableAmount();
            else healableFill.fillAmount = healable > 0f ? Mathf.Clamp01((health + healable) / 32f) : 0f;
        }

        if (rideHealth != null)
        {
            float h = rideHealth();
            rideFill.fillAmount = Mathf.Clamp01(Mathf.Ceil(h / 2f) / 32f);
            rideArmorFill.fillAmount = Mathf.Clamp01(Mathf.Ceil(h) / 32f);
        }

        if (boss != null)
        {
            bossBar.gameObject.SetActive(true);
            if (!bossFilled) FillBossHp(dt);
            else
            {
                float v = Mathf.Ceil(boss.CurrentHealth * 32f / boss.MaxHealth);
                if (v <= 1f && boss.CurrentHealth > 1f) v = 2f;       // nunca mostra vazia com vida sobrando
                bossFill.fillAmount = Mathf.Clamp01(v / 32f);
            }
        }
    }

    void FillBossHp(float dt)                                   // enchimento 1 unidade a cada 0.033 s + som
    {
        bossFill.fillAmount = bossFilling / 32f;
        bossFillTimer += dt;
        if (bossFillTimer > 0.033f)
        {
            bossFilling++;
            if (bossFillClip != null) audioSrc.PlayOneShot(bossFillClip, bossFillVolume);
            bossFillTimer = 0f;
        }
        if (bossFilling >= 32) bossFilled = true;
    }

    void ProcessPlayerBarSize()                                 // process_player_bar_size
    {
        if (player == null || Mathf.Approximately(player.maxHealth, lastMaxHealth)) return;
        lastMaxHealth = player.maxHealth;
        float y = 56f - (player.maxHealth - 16f) * 2f;
        float h = 52f + (player.maxHealth - 16f) * 2f;
        playerBar.anchoredPosition = new Vector2(playerBar.anchoredPosition.x, -y);
        playerBar.sizeDelta = new Vector2(playerBar.sizeDelta.x, h);
        SetFlash(playerFrame, 1f); playerFlashTimer = 0.04f;                              // pisca ao mudar de tamanho
    }

    void ProcessPlayerFlash(float dt)
    {
        if (playerFlashTimer > 0f)
        {
            playerFlashTimer -= dt;
            if (playerFlashTimer <= 0f) SetFlash(playerFrame, 0f);
        }
    }

    static void SetFlash(Image img, float v)
    {
        if (img != null && img.material != null && img.material.HasProperty("_Flash"))
            img.material.SetFloat("_Flash", v);
    }

    // ---------------------------------------------------------------- Healable (LifeSteal)
    void OnHealableAmount(float amount) { healable = amount; }
    void HideHealableAmount() { healable = 0f; if (healableFill != null) healableFill.fillAmount = 0f; }

    // ---------------------------------------------------------------- Boss
    public void SetupBossHealth(IBossHealth b)
    {
        boss = b;
        bossFilled = false; bossFilling = 0; bossFillTimer = 0f;
        b.Damaged += OnBossDamaged;
    }

    public void HideBossHp()
    {
        if (boss != null) boss.Damaged -= OnBossDamaged;
        bossBar.gameObject.SetActive(false);
        bossFilled = false; bossFilling = 0;
        boss = null;
    }

    void OnBossDamaged(float _) { BlinkBoss(); }

    void BlinkBoss()                                            // BossBar.blink: 0.032 s de flash branco
    {
        if (bossBlinkRoutine != null) StopCoroutine(bossBlinkRoutine);
        bossBlinkRoutine = StartCoroutine(BossBlinkCo());
    }

    IEnumerator BossBlinkCo()
    {
        SetFlash(bossFrame, 0.35f);
        bossFill.color = new Color(1f, 1f, 1f, 1f);
        if (bossFlashMat != null) bossFill.material = bossFlashMat;
        SetFlash(bossFill, 1f);
        yield return new WaitForSecondsRealtime(0.032f);
        SetFlash(bossFrame, 0f);
        SetFlash(bossFill, 0f);
    }

    public void SetBossBarStyle(BossBarStyle style)
    {
        Sprite t;
        switch (style)
        {
            case BossBarStyle.Lumine: t = barLumine; break;
            case BossBarStyle.Mystery: t = barMystery; break;
            case BossBarStyle.Secret: t = barSecret; break;
            case BossBarStyle.Secret2: t = barSecret2; break;
            case BossBarStyle.Sigma: t = barSigma; break;
            default: t = barBoss; break;
        }
        if (t != null) bossFrame.sprite = t/*MakeSprite(t, BarBorder)*/;
    }

    // ---------------------------------------------------------------- Fader das barras (BarFader.gd / BossBar.gd)
    void ProcessBarFaders(float dt)
    {
        if (player == null || cam == null) return;
        Vector2 rel = (player.transform.position - cam.transform.position) * pixelsPerUnit;   // px, y para cima
        bool nearY = rel.y > -10f;                                  // player.y < center.y + 10 (Godot)
        bool nearLeft = rel.x < -199f + 36f && nearY;               // perto da barra do X
        bool nearRight = rel.x > 199f - 36f && nearY;               // perto da barra do chefe

        // fade_out: 0.1 s até 0.1 ; fade_in: 0.6 s até 1.0
        playerFadeTarget = nearLeft ? 0.1f : 1f;
        bossFadeTarget = nearRight ? 0.1f : 1f;
        float spL = nearLeft ? 0.9f / 0.1f : 0.9f / 0.6f;
        float spR = nearRight ? 0.9f / 0.1f : 0.9f / 0.6f;
        playerGroup.alpha = Mathf.MoveTowards(playerGroup.alpha, playerFadeTarget, spL * dt);
        rideGroup.alpha = playerGroup.alpha;
        rideArmorGroup.alpha = playerGroup.alpha;
        bossGroup.alpha = Mathf.MoveTowards(bossGroup.alpha, bossFadeTarget, spR * dt);
    }

    // ---------------------------------------------------------------- Foco bike / ride armor
    void ChangeCameraFocus(bool onRide)
    {
        if (!onRide) FocusOnBar(playerBar, rideBar, -14f, Color.white);
        else FocusOnBar(rideBar, playerBar, 13f, Color.gray);
    }

    void RidearmorMoveIn()
    {
        rideArmorBar.gameObject.SetActive(true);
        FocusOnBar(rideArmorBar, playerBar, 13f, Color.gray);
    }

    void RidearmorMoveOut() { FocusOnBar(playerBar, rideArmorBar, -14f, Color.white); }

    /// <summary>tween_focus_on_bar: a barra em foco vai para x=8, a outra para otherX, e o X escurece/clareia (0.2 s).</summary>
    void FocusOnBar(RectTransform focus, RectTransform other, float otherX, Color tint)
    {
        if (focusRoutine != null) StopCoroutine(focusRoutine);
        focusRoutine = StartCoroutine(FocusCo(focus, other, otherX, tint));
    }

    IEnumerator FocusCo(RectTransform focus, RectTransform other, float otherX, Color tint)
    {
        float fx = focus.anchoredPosition.x, ox = other.anchoredPosition.x;
        Color c0 = playerFrame.color;
        for (float t = 0f; t < 0.2f; t += Time.unscaledDeltaTime)
        {
            float k = t / 0.2f;
            focus.anchoredPosition = new Vector2(Mathf.Lerp(fx, 8f, k), focus.anchoredPosition.y);
            other.anchoredPosition = new Vector2(Mathf.Lerp(ox, otherX, k), other.anchoredPosition.y);
            Tint(Color.Lerp(c0, tint, k));
            yield return null;
        }
        focus.anchoredPosition = new Vector2(8f, focus.anchoredPosition.y);
        other.anchoredPosition = new Vector2(otherX, other.anchoredPosition.y);
        Tint(tint);
        if (other == rideArmorBar && otherX < 0f) rideArmorBar.gameObject.SetActive(false);
    }

    void Tint(Color c)                                          // modulate do X Bar inteiro (filhos herdam)
    {
        barTint = new Color(c.r, c.g, c.b, 1f);
        playerFrame.color = barTint;
        weaponFrame.color = barTint;
        healableFill.color = new Color(0.737f, 0.094f, 0.094f) * barTint;
    }

    // ---------------------------------------------------------------- Arma (WeaponBar.gd)
    public void DisplayWeapon(X8HudWeapon w)
    {
        if (w == null || w.IsBuster)
        {
            weapon = null;
            weaponBar.gameObject.SetActive(false);
            weaponIcon.gameObject.SetActive(false);
            UnhideSpecial();                                       // sinal "hidden"
            return;
        }
        weapon = w;
        weaponIcon.sprite = w.icon;
        weaponFill.color = w.ammoColor;
        weaponBar.gameObject.SetActive(true);
        weaponIcon.gameObject.SetActive(true);
        ProcessWeaponBar();
        // sinal "displayed": XDrive e GigaCrash escondem a barra especial
        if (w.name == "XDrive" || w.name == "GigaCrash") HideSpecial(); else UnhideSpecial();
    }

    void ProcessWeaponBar()
    {
        if (weapon == null) return;
        float v = weapon.maxAmmo > 0f ? Mathf.InverseLerp(0f, weapon.maxAmmo, weapon.currentAmmo) * 28f : 0f;
        if (weapon.currentAmmo > 0f && weapon.currentAmmo < 1f) v = 1f;
        weaponFill.fillAmount = v / 32f;
    }

    /// <summary>Recorta o ícone 16x16 da arma no retângulo (3,3,10,10), como o AtlasTexture do Hud.tscn.</summary>
    public static Sprite CropWeaponIcon(Texture2D icon16)
    {
        icon16.filterMode = FilterMode.Point;
        return Sprite.Create(icon16, new Rect(3, icon16.height - 3 - 10, 10, 10), new Vector2(0.5f, 0.5f), 1f);
    }

    // ---------------------------------------------------------------- Barra especial (SpecialBar.gd)
    void ActivateSpecial(ISpecialWeapon w)
    {
        specialRoot.gameObject.SetActive(true);
        if (w.Name == "XDrive") { hermesFill.gameObject.SetActive(true); icarusFill.gameObject.SetActive(false); hermesWeapon = w; }
        else { icarusFill.gameObject.SetActive(true); hermesFill.gameObject.SetActive(false); icarusWeapon = w; }
    }

    void DeactivateSpecial(ISpecialWeapon w)
    {
        if (w.Name == "XDrive") { hermesFill.gameObject.SetActive(false); hermesBlink.gameObject.SetActive(false); }
        else { icarusFill.gameObject.SetActive(false); icarusBlink.gameObject.SetActive(false); }
    }

    void ProcessSpecialBar(float dt)
    {
        if (!specialRoot.gameObject.activeSelf) return;
        specialBlinkTimer += dt * 30f;
        bool h = hermesWeapon != null && hermesWeapon.Active;
        bool i = icarusWeapon != null && icarusWeapon.Active;
        if (h)
        {
            float v = Ratio(hermesWeapon) * 43f;
            hermesFill.fillAmount = v / 43f;
            hermesBlink.gameObject.SetActive(v >= 43f);
            if (v >= 43f) SetAlpha(hermesBlink, Mathf.Sin(specialBlinkTimer));
        }
        else if (i)
        {
            float v = Ratio(icarusWeapon) * 43f;
            icarusFill.fillAmount = v / 43f;
            icarusBlink.gameObject.SetActive(v >= 43f);
            if (v >= 43f) SetAlpha(icarusBlink, Mathf.Sin(specialBlinkTimer));
        }
        else HideSpecial();
    }

    static float Ratio(ISpecialWeapon w) => w.MaxAmmo > 0f ? Mathf.Clamp01(w.CurrentAmmo / w.MaxAmmo) : 0f;
    static void SetAlpha(Image im, float a) { var c = im.color; c.a = Mathf.Clamp01(a); im.color = c; }

    void HideSpecial()
    {
        specialRoot.gameObject.SetActive(false);
        hermesBlink.gameObject.SetActive(false);
        icarusBlink.gameObject.SetActive(false);
    }

    void UnhideSpecial()
    {
        string set = currentArmorSet != null ? currentArmorSet() : "none";
        if (set == "hermes")
        {
            specialRoot.gameObject.SetActive(true);
            hermesFill.gameObject.SetActive(true); icarusFill.gameObject.SetActive(false); icarusBlink.gameObject.SetActive(false);
        }
        else if (set == "icarus")
        {
            specialRoot.gameObject.SetActive(true);
            icarusFill.gameObject.SetActive(true); hermesFill.gameObject.SetActive(false); hermesBlink.gameObject.SetActive(false);
        }
        else specialRoot.gameObject.SetActive(false);
    }

    void HideOrShowSpecial()                                    // "collected" (um frame depois)
    {
        StartCoroutine(HideOrShowCo());
    }

    IEnumerator HideOrShowCo()
    {
        yield return null;
        string set = currentArmorSet != null ? currentArmorSet() : "none";
        if (set == "hermes" || set == "icarus") UnhideSpecial(); else HideSpecial();
    }

    // ---------------------------------------------------------------- Fade de tela
    void StartFadeOut() { fadeOut = true; fadeFinishedSent = false; }
    void StartFinalFadeOut() { fadeOut = true; fadeToWhite = true; fadeFinishedSent = false; }

    /// <summary>Volta a mostrar a tela (usado ao começar uma fase nova/recarregar).</summary>
    public void ResetFade() { fadeOut = false; fadeToWhite = false; fadeFinishedSent = false; fadeAlpha = 1.4f; }

    void ProcessFade(float dt)
    {
        if (fadeOut && fadeAlpha < 1f)
        {
            if (player != null && player.CurrentHealth <= 0f) whiteScreen.gameObject.SetActive(true);
            fadeAlpha += dt * 2f;
        }
        else if (fadeOut && fadeAlpha >= 1f)
        {
            if (!fadeFinishedSent) { fadeFinishedSent = true; FadeOutFinished?.Invoke(); }
        }
        else if (!fadeOut && fadeAlpha > 0f)
        {
            fadeAlpha -= dt * 2f;
        }
        Color c = fadeToWhite ? Color.white : Color.black;
        c.a = Mathf.Clamp01(fadeAlpha);
        blackScreen.color = c;
        blackScreen.enabled = c.a > 0f;
    }
}
