using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Porte de InputManager.gd + camada de input do jogo.
/// - Lê o Input Manager clássico da Unity (nomes: Horizontal, Vertical, Jump, Fire1, Fire3).
/// - Permite REMAPEAR teclas em runtime (o Input Manager clássico não permite): rebinds salvos em X8Save.ModifiedKeys.
/// - Dash por toque duplo (config "DashCommand"): →→ na direção em que o X olha vira um "Fire3" virtual.
///
/// Ações lógicas (iguais ao Godot): move_left, move_right, move_up, move_down, jump, dash, shot, alt_fire.
/// Use X8Input.GetButtonDown("Jump") etc. no lugar de Input.GetButtonDown (o PlayerController2D já usa).
/// Cria-se sozinho (RuntimeInitializeOnLoad).
/// </summary>
public class X8Input : MonoBehaviour
{
    public static X8Input Instance { get; private set; }

    // nome do botão do Input Manager -> ação lógica
    static readonly Dictionary<string, string> ButtonToAction = new Dictionary<string, string>
    { { "Jump", "jump" }, { "Fire3", "dash" }, { "Fire1", "shot" } };

    // teclas padrão de cada ação rebindável (só usadas quando existe override)
    public static readonly string[] RebindableActions = { "move_left", "move_right", "move_up", "move_down", "jump", "dash", "shot", "alt_fire" };

    // ---- estado de combos ----
    const float TimingLeeway = 0.25f;
    static readonly string[] Observed = { "move_right", "move_left", "move_up", "move_down" };
    static readonly List<string> lastInputs = new List<string>();
    static readonly List<float> lastTimings = new List<float>();
    static readonly Dictionary<string, X8InputCombo> combos = new Dictionary<string, X8InputCombo>();
    static string comboKeyAction = "";        // ação cujo soltar encerra o combo
    static bool virtualDashHeld;
    static int virtualDashDownFrame = -1;
    static float prevH, prevV;

    // ---- rebind ----
    public static event Action<string, string> DoubleDetected;          // (tecla, ação em conflito)

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Boot()
    {
        if (Instance) return;
        var go = new GameObject("X8Input"); DontDestroyOnLoad(go); Instance = go.AddComponent<X8Input>();
    }

    void OnEnable() { X8Configurations.ValueChanged += OnConfig; X8Save.Loaded += RefreshCombos; }
    void OnDisable() { X8Configurations.ValueChanged -= OnConfig; X8Save.Loaded -= RefreshCombos; }
    void Start() { RefreshCombos(); }
    void OnConfig(string key) { if (key == "DashCommand") RefreshCombos(); }

    static void RefreshCombos()
    {
        if (X8Configurations.GetBool("DashCommand")) combos["dash"] = new X8InputCombo(new[] { "move_right", "move_right" }, 0.25f);
        else combos.Remove("dash");
    }

    // ============================================================ leitura (API pública)
    public static float GetAxisRaw(string axis)
    {
        if (axis == "Horizontal")
        {
            if (HasOverride("move_left") || HasOverride("move_right"))
                return (IsActionHeld("move_right") ? 1f : 0f) - (IsActionHeld("move_left") ? 1f : 0f);
        }
        else if (axis == "Vertical")
        {
            if (HasOverride("move_up") || HasOverride("move_down"))
                return (IsActionHeld("move_up") ? 1f : 0f) - (IsActionHeld("move_down") ? 1f : 0f);
        }
        return Input.GetAxisRaw(axis);
    }

    public static bool GetButton(string button)
    {
        bool v = button == "Fire3" && virtualDashHeld;
        return v || (ButtonToAction.TryGetValue(button, out var a) && HasOverride(a) ? Key(a, 0) : Input.GetButton(button));
    }

    public static bool GetButtonDown(string button)
    {
        bool v = button == "Fire3" && virtualDashDownFrame == Time.frameCount;
        return v || (ButtonToAction.TryGetValue(button, out var a) && HasOverride(a) ? Key(a, 1) : Input.GetButtonDown(button));
    }

    public static bool GetButtonUp(string button)
    {
        return ButtonToAction.TryGetValue(button, out var a) && HasOverride(a) ? Key(a, 2) : Input.GetButtonUp(button);
    }

    /// <summary>Ação lógica segurada (move_left..., alt_fire). Sem override, usa os eixos/teclas padrão.</summary>
    public static bool IsActionHeld(string action)
    {
        if (HasOverride(action)) return Key(action, 0);
        switch (action)
        {
            case "move_left": return Input.GetAxisRaw("Horizontal") < -0.3f;
            case "move_right": return Input.GetAxisRaw("Horizontal") > 0.3f;
            case "move_up": return Input.GetAxisRaw("Vertical") > 0.3f;
            case "move_down": return Input.GetAxisRaw("Vertical") < -0.3f;
            case "alt_fire": return Input.GetButton("Fire2");
            case "jump": return Input.GetButton("Jump");
            case "dash": return GetButton("Fire3");
            case "shot": return Input.GetButton("Fire1");
        }
        return false;
    }

    // ---- "just pressed/released" das ações lógicas (comparando com o quadro anterior) ----
    static readonly Dictionary<string, bool> prevHeld = new Dictionary<string, bool>();
    static readonly Dictionary<string, int> prevFrame = new Dictionary<string, int>();
    static readonly Dictionary<string, bool> heldAtPrevFrame = new Dictionary<string, bool>();

    /// <summary>Equivale a Input.is_action_just_pressed(action).</summary>
    public static bool IsActionDown(string action) { bool now = IsActionHeld(action); return now && !PrevHeld(action); }
    /// <summary>Equivale a Input.is_action_just_released(action).</summary>
    public static bool IsActionUp(string action) { bool now = IsActionHeld(action); return !now && PrevHeld(action); }

    static bool PrevHeld(string action) => heldAtPrevFrame.TryGetValue(action, out var v) && v;

    void LateUpdate()
    {
        foreach (var a in RebindableActions) heldAtPrevFrame[a] = IsActionHeld(a);
    }

    // ============================================================ rebind
    static bool HasOverride(string action) => X8Save.ModifiedKeys.ContainsKey(action);

    static bool Key(string action, int mode)
    {
        if (!X8Save.ModifiedKeys.TryGetValue(action, out var s) || !Enum.TryParse(s, out KeyCode k)) return false;
        return mode == 0 ? Input.GetKey(k) : mode == 1 ? Input.GetKeyDown(k) : Input.GetKeyUp(k);
    }

    public static KeyCode? GetBoundKey(string action) =>
        X8Save.ModifiedKeys.TryGetValue(action, out var s) && Enum.TryParse(s, out KeyCode k) ? k : (KeyCode?)null;

    /// <summary>Define uma nova tecla. Se já usada por outra ação, dispara DoubleDetected e NÃO aplica (retorna false).</summary>
    public static bool SetNewActionKey(string action, KeyCode key, bool allowDuplicate = false)
    {
        foreach (var kv in X8Save.ModifiedKeys)
            if (kv.Key != action && kv.Value == key.ToString() && !allowDuplicate) { DoubleDetected?.Invoke(key.ToString(), kv.Key); return false; }
        X8Save.ModifiedKeys[action] = key.ToString();
        X8Save.Save();
        return true;
    }

    public static void ClearKeybinds() { X8Save.ClearKeybinds(); }

    /// <summary>Descobre a próxima tecla pressionada (para a tela de "pressione uma tecla"). Chame em Update; retorna null se nenhuma.</summary>
    public static KeyCode? PollAnyKey()
    {
        if (!Input.anyKeyDown) return null;
        foreach (KeyCode k in Enum.GetValues(typeof(KeyCode))) if (Input.GetKeyDown(k)) return k;
        return null;
    }

    // ============================================================ combos (dash por toque duplo)
    void Update()
    {
        float h = GetAxisRaw("Horizontal"), v = GetAxisRaw("Vertical");
        if (Mathf.Abs(h) > 0.3f && Mathf.Abs(prevH) <= 0.3f) Push(h > 0 ? "move_right" : "move_left");
        if (Mathf.Abs(v) > 0.3f && Mathf.Abs(prevV) <= 0.3f) Push(v > 0 ? "move_up" : "move_down");
        prevH = h; prevV = v;

        if (GamePause.IsPaused) return;
        foreach (var kv in combos)
        {
            if (lastInputs.Count == 0) break;
            string last = lastInputs[lastInputs.Count - 1];
            string comboLast = kv.Value.inputs[kv.Value.inputs.Length - 1];
            bool facingBack = FacingBack();
            bool lastMatches = last == comboLast || (facingBack && last == X8Tools.FlipInput(comboLast));
            if (lastMatches && kv.Value.Matches(lastInputs, lastTimings, TimingLeeway, facingBack))
            {
                if (kv.Key == "dash") { virtualDashHeld = true; virtualDashDownFrame = Time.frameCount; }
                comboKeyAction = last;
                lastInputs.Clear(); lastTimings.Clear();
            }
        }

        if (comboKeyAction != "" && !IsActionHeld(comboKeyAction))     // soltou a direção: solta o dash virtual
        {
            virtualDashHeld = false; comboKeyAction = "";
        }
    }

    static void Push(string action)
    {
        foreach (var o in Observed) if (o == action) { lastInputs.Add(action); lastTimings.Add(Time.unscaledTime); break; }
        if (lastInputs.Count > 8) { lastInputs.RemoveAt(0); lastTimings.RemoveAt(0); }
    }

    static bool FacingBack() => X8GameManager.Player && X8GameManager.Player.Facing == -1;
}
