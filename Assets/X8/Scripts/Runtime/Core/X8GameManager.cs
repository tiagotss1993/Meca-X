using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Porte de GameManager.gd (autoload). Cria-se sozinho (RuntimeInitializeOnLoad) e persiste entre cenas.
/// Estado estático para acesso fácil: X8GameManager.Player, .Checkpoint, .Collectibles ...
///
/// Convenção de cenas (ajuste em SceneNameFor): "Stage_<Nome>", "StageSelect", "WeaponGet", "BossIntro",
/// "Title", "Intro", "Disclaimer", "FinalCutscene", "Credits", "IGTScreen", "Intro_NoahsPark".
/// Pausa: usa GamePause (contador de fontes) e NÃO mexe em Time.timeScale.
/// </summary>
public class X8GameManager : MonoBehaviour
{
    public const string Codename = "X8FC";
    public const string Version = "1.0.0.9";
    public const string PlayerLifeCount = "player_lives";

    public static X8GameManager Instance { get; private set; }

    // ---- estado ----
    public static PlayerController2D Player;
    public static Camera MainCamera;                 // preencha (CameraController2D faz Start) ou usa Camera.main
    public static string State = "Normal";           // Normal / Cutscene / StageClear
    public static readonly List<string> Collectibles = new List<string>();
    public static readonly List<string> EquipExceptions = new List<string>();
    public static readonly HashSet<string> SeenDialogues = new HashSet<string>();
    public static bool EquipHearts = true, EquipSubtanks = true;
    public static string CurrentLevel;
    public static X8Checkpoint Checkpoint;
    public static bool TimeAttack;
    public static bool PlayerDied;
    public static bool WonAgainstFinalBoss;
    public static bool UsedCheats;
    public static bool DebugGoToNextStage;
    public static string WeaponGot = "none";
    public static string[] CurrentArmor = new string[0];
    public static float StageStartTime;

    // distâncias (px do Godot → unidades)
    public static Vector2 MaximumDistance = new Vector2(480f, 320f) / X8Tools.PPU;
    public static Vector2 MaximumBikeDistance = new Vector2(199f, 100f) / X8Tools.PPU;

    static Vector2 lastPlayerPosition;
    float endStageTimer;
    public static event Action LevelStarted;

    // ------------------------------------------------------------------ boot
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Boot()
    {
        if (Instance != null) return;
        var go = new GameObject("X8GameManager");
        DontDestroyOnLoad(go);
        Instance = go.AddComponent<X8GameManager>();
    }

    void Awake()
    {
        Debug.Log("GameManager: Initializing...");
        X8BossRng.Initialize();
        X8Save.LoadSave();
        SceneManager.sceneLoaded += OnSceneLoaded;
        GamePause.Changed += OnPauseChanged;
    }
    static void OnPauseChanged(bool paused) { if (paused) X8GameEvents.EmitPause(); else X8GameEvents.EmitUnpause(); }
    void OnDestroy() { SceneManager.sceneLoaded -= OnSceneLoaded; GamePause.Changed -= OnPauseChanged; }

    void OnSceneLoaded(Scene s, LoadSceneMode m)
    {
        // equivalente a restart_level()/on_level_start() depois de trocar/recarregar a cena
        GamePause.ForceUnpause();
        OnLevelStart();
    }

    void Update()
    {
        // handle_end_of_level (Godot usa physics delta; aqui o relógio roda com o jogo pausado de propósito)
        if (endStageTimer > 0f)
        {
            endStageTimer += Time.unscaledDeltaTime;
            if (endStageTimer > 1f) GamePause.ForceUnpause();
        }
        if (Input.GetKeyDown(KeyCode.F11))
        {
            Screen.fullScreen = !Screen.fullScreen;
            X8Save.SetConfig("Fullscreen", Screen.fullScreen);
            X8Save.Save();
        }
    }

    // ------------------------------------------------------------------ início de fase
    public static void OnLevelStart()
    {
        lastPlayerPosition = Vector2.zero;
        Player = FindFirstObjectByType<PlayerController2D>();
        MainCamera = Camera.main;
        State = "Normal";
        if (Instance) Instance.endStageTimer = 0f;
        X8BossRng.ResetSeed();
        StageStartTime = Time.time;
        AddCollectiblesToPlayer();
        X8GameEvents.EmitStageStart();
        PositionPlayerOnCheckpoint();
        X8GameEvents.EmitPlayStageSong();
        LevelStarted?.Invoke();
    }

    public static void StartLevel(string stageName)
    {
        ClearCheckpoint();
        SetPlayerLivesToAtLeast2();
        CurrentLevel = stageName;
        LoadScene(stageName == "NoahsPark" ? "Intro_NoahsPark" : "Stage_" + stageName);
    }

    static void LoadScene(string name) => SceneManager.LoadScene(name);
    public static void RestartLevel() => SceneManager.LoadScene(SceneManager.GetActiveScene().name);

    public static void SetPlayerLivesToAtLeast2()
    {
        if (!X8GlobalVariables.Exists(PlayerLifeCount) || X8GlobalVariables.GetInt(PlayerLifeCount) < 2)
            X8GlobalVariables.Set(PlayerLifeCount, 2);
    }

    // ------------------------------------------------------------------ navegação
    public static void GoToIntro() => LoadScene("Intro");
    public static void GoToDisclaimer() => LoadScene("Disclaimer");
    public static void GoToIgt() => LoadScene("IGTScreen");
    public static void GoToLumineBossTest() { LoadScene("SeraphTest"); Checkpoint = null; }
    public static void GoToStageSelect() => LoadScene("StageSelect");
    public static void GoToWeaponGet() { LoadScene("WeaponGet"); }
    public static void GoToEndCutscene() { LoadScene("FinalCutscene"); }
    public static void GoToCredits() { LoadScene("Credits"); }
    public static X8StageInfo CurrentStageInfo;
    public static void GoToStageIntro(X8StageInfo stage) { CurrentStageInfo = stage; LoadScene("BossIntro"); }

    // ------------------------------------------------------------------ fim de fase / morte
    public static void EndLevel()
    {
        X8GameEvents.EmitFadeOut();
        Instance.endStageTimer = 0.01f;
        GamePause.Pause("EndLevel");
        DebugGoToNextStage = true;
        X8Save.Save();
    }

    public static void EndGame()
    {
        X8GameEvents.EmitFinalFadeOut();
        Instance.endStageTimer = 0.01f;
        GamePause.Pause("EndGame");
        DebugGoToNextStage = true;
        WonAgainstFinalBoss = true;
        X8Save.Save();
    }

    public static void OnDeath()
    {
        X8GameEvents.EmitFadeOut();
        Instance.endStageTimer = 0.01f;
        GamePause.Pause("Death");
        X8BossRng.PlayerDied();
        X8Save.Save();
        PlayerDied = true;
    }

    /// <summary>Chame quando o fade-out terminar (a tela de fade da UI).</summary>
    public static void FinishedFadeOut()
    {
        if (PlayerDied)
        {
            PlayerDied = false;
            if (CurrentLevel == "NoahsPark") RestartLevel();
            else if (X8GlobalVariables.GetInt(PlayerLifeCount) > 0) { HandlePlayerDeath(); RestartLevel(); }
            else { X8GameEvents.EmitGameOver(); GoToStageSelect(); }
        }
        else
        {
            if (WonAgainstFinalBoss) { WonAgainstFinalBoss = false; GoToEndCutscene(); }
            else if (!string.IsNullOrEmpty(WeaponGot) && WeaponGot != "none") GoToWeaponGet();
            else GoToStageSelect();
        }
    }

    static void HandlePlayerDeath()
    {
        int lives = X8GlobalVariables.GetInt(PlayerLifeCount);
        X8GlobalVariables.Set(PlayerLifeCount, lives - 1);
    }

    // ------------------------------------------------------------------ checkpoint
    public static void ReachedCheckpoint(X8Checkpoint c)
    {
        if (TimeAttack) return;
        if (Checkpoint == null || c.id > Checkpoint.id) SetCheckpoint(c);
    }

    public static void SetCheckpoint(X8Checkpoint c)
    {
        Checkpoint = c;
        X8GameEvents.EmitReachedCheckpoint(c);
    }

    public static void ClearCheckpoint() => Checkpoint = null;

    public static void PositionPlayerOnCheckpoint()
    {
        if (!Player || TimeAttack || Checkpoint == null) return;
        Player.transform.position = new Vector3(Checkpoint.respawnPosition.x, Checkpoint.respawnPosition.y, Player.transform.position.z);
        Player.SetFacing(Checkpoint.characterDirection);
        if (!string.IsNullOrEmpty(Checkpoint.lastDoorName))
        {
            var door = GameObject.Find(Checkpoint.lastDoorName);
            if (door) door.SendMessage("ReachedCheckpoint", SendMessageOptions.DontRequireReceiver);
        }
        X8GameEvents.EmitMovedPlayerToCheckpoint(Checkpoint);
    }

    // ------------------------------------------------------------------ coletáveis (corações, tanques, armadura)
    public static void AddCollectiblesToPlayer()
    {
        if (!Player) return;
        foreach (var c in Collectibles)
            if (!HasEquipException(c)) Player.SendMessage("EquipParts", c, SendMessageOptions.DontRequireReceiver);
        Player.SendMessage("FinishedEquipping", SendMessageOptions.DontRequireReceiver);
    }

    public static bool HasEquipException(string c)
    {
        if (IsArmor(c)) { foreach (var e in EquipExceptions) if (c.Contains(e)) return true; }
        else if (IsHeart(c)) { if (!EquipHearts) return true; }
        else if (IsSubtank(c)) { if (!EquipSubtanks) return true; }
        return false;
    }

    public static void AddEquipException(string part) { EquipExceptions.Remove(part); EquipExceptions.Add(part); }
    public static void RemoveEquipException(string part) => EquipExceptions.Remove(part);

    public static void AddCollectibleToSaveData(string c)
    {
        if (Collectibles.Contains(c)) Collectibles.Remove(c);     // reposition: vai pro fim
        Collectibles.Add(c);
    }
    public static void RemoveCollectibleFromSaveData(string c) => Collectibles.Remove(c);
    public static bool IsCollectibleInSaveData(string c) => Collectibles.Contains(c);

    public static bool IsArmor(string n) => n.Contains("hermes") || n.Contains("icarus");
    public static bool IsHeart(string n) => n.Contains("life_up");
    public static bool IsSubtank(string n) => n.Contains("tank");

    public static void FillSubtanks() => X8Subtanks.AddToSubtank(900f);

    // ------------------------------------------------------------------ jogador / proximidade (unidades Unity)
    public static bool IsPlayerInScene => Player != null;

    public static Vector2 GetPlayerPosition()
    {
        if (Player) lastPlayerPosition = Player.transform.position;
        return lastPlayerPosition;
    }
    public static int GetPlayerFacingDirection() => Player ? Player.Facing : 1;

    public static void StopCharacterInputs() { if (Player) Player.CutsceneDeactivate(); }
    public static void ResumeCharacterInputs() { if (Player) Player.StartListeningToInputs(); }

    Camera Cam => MainCamera ? MainCamera : (MainCamera = Camera.main);

    public static bool IsOnScreen(Vector2 pos)
    {
        var c = Instance.Cam; if (!c) return false;
        Vector2 cc = c.transform.position;
        return Mathf.Abs(cc.x - pos.x) < 230f / X8Tools.PPU && Mathf.Abs(cc.y - pos.y) < 150f / X8Tools.PPU;
    }
    public static bool PreciseIsOnScreen(Vector2 pos)
    {
        var c = Instance.Cam; if (!c) return false;
        Vector2 cc = c.transform.position;
        return Mathf.Abs(cc.x - pos.x) < 200f / X8Tools.PPU && Mathf.Abs(cc.y - pos.y) < 128f / X8Tools.PPU;
    }
    public static bool IsOnCamera(Transform t)
    {
        var c = Instance.Cam; if (!c) return false;
        return IsPosNearby(c.transform.position, t.position, new Vector2(196f + 64f, 112f + 64f) / X8Tools.PPU);
    }
    public static bool IsPlayerNearby(Transform t) => Player && IsPosNearby(Player.transform.position, t.position, MaximumDistance);
    public static bool IsNearby(Transform a, Transform b, Vector2 dist) => a && b && IsPosNearby(a.position, b.position, dist);
    public static bool IsPosNearby(Vector2 a, Vector2 b, Vector2 d) => Mathf.Abs(a.x - b.x) < d.x && Mathf.Abs(a.y - b.y) < d.y;

    // bikes (ride chasers)
    public static readonly List<GameObject> Bikes = new List<GameObject>();
    public static void AddBike(GameObject b) => Bikes.Add(b);
    public static bool IsBikeNearby(GameObject obj)
    {
        foreach (var b in Bikes)
            if (b && b != obj && IsNearby(obj.transform, b.transform, MaximumBikeDistance) && b.GetComponent<IHasHealth>()?.HasHealth == true)
                return true;
        return false;
    }

    // ------------------------------------------------------------------ cutscenes / estado
    public static void ChangeState(string s) => State = s;
    public static void StartBoss() => X8GameEvents.EmitBossCutsceneStart();
    public static void EmitIntroSignal() => X8GameEvents.EmitIntroX();
    public static void StartEndCutscene() { State = "Cutscene"; X8GameEvents.EmitEndCutsceneStart(); }
    public static void StartCutscene() { State = "Cutscene"; X8GameEvents.EmitCutsceneStart(); }
    public static void EndCutscene() { State = "Normal"; X8GameEvents.EmitCutsceneOver(); }
    public static void EndBossDeathCutscene() { State = "StageClear"; ClearCheckpoint(); X8GameEvents.EmitStageClear(); }

    public static void SaveSeenDialogue(string d) => SeenDialogues.Add(d);
    public static bool WasDialogueSeen(string d) => SeenDialogues.Contains(d);

    public static void HalfMusicVolume() => X8GameEvents.EmitHalfMusicVolume();
    public static void NormalMusicVolume() => X8GameEvents.EmitNormalMusicVolume();

    // ------------------------------------------------------------------ weapon get / progresso
    public static void PrepareWeaponGet(string weapon, string[] armor) { WeaponGot = weapon; CurrentArmor = armor ?? new string[0]; }
    public static void FinishWeaponGet() { WeaponGot = "none"; CurrentArmor = new string[0]; }
    public static bool HasBeatenTheGame() => X8GlobalVariables.GetBool("seraph_lumine_defeated");
    public static bool IsCheating() => !Application.isEditor && UsedCheats;

    // ------------------------------------------------------------------ drops (get_next_spawn_item)
    public enum Drop { None, SmallHeal, Heal, SmallAmmo, Ammo, ExtraLife }

    /// <summary>Sorteia o drop de um inimigo (porcentagens iguais às do Godot). Instancie o prefab correspondente.</summary>
    public static Drop GetNextSpawnItem(float dropChance = 25f, float smallHealth = 30f, float bigHealth = 15f,
                                        float smallAmmo = 15f, float bigAmmo = 10f, float extraLife = 0.1f)
    {
        float chance = UnityEngine.Random.value * 100f;
        if (!(chance > 0f && chance < dropChance)) return Drop.None;
        float shc = smallHealth, bhc = shc + bigHealth, sac = bhc + smallAmmo, bac = sac + bigAmmo, elc = bac + extraLife;
        float c = UnityEngine.Random.value * elc;
        if (c > 0f && c < shc) return Drop.SmallHeal;
        if (c > shc && c < bhc) return Drop.Heal;
        if (c > bhc && c < sac) return Drop.SmallAmmo;
        if (c > sac && c < bac) return Drop.Ammo;
        if (c > bac && c < elc) return Drop.ExtraLife;
        return Drop.None;
    }
}

/// <summary>Implemente em motos/inimigos que usam has_health() no Godot.</summary>
public interface IHasHealth { bool HasHealth { get; } }

/// <summary>Porte de StageInfo (resource): dados de intro de fase/chefe. Crie via Assets > Create > X8 > Stage Info.</summary>
[CreateAssetMenu(menuName = "X8/Stage Info", fileName = "StageInfo")]
public class X8StageInfo : ScriptableObject
{
    public string stageName;           // "Sunflower"
    public string bossName;
    public Sprite bossPortrait;
    public AudioClip bossIntroSong;
}
