using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Grade 2x2 de Sub Tanks do menu de pausa (Options/Pause.tscn "Subtank Group" + PauseSubtank.gd).
/// Monta tudo por código dentro do RectTransform em que este componente estiver (ex.: o painel do seu menu de pausa).
/// Cada botão 18x18 mostra selectable_subtank.png com a barra de enchimento (4x15). Escondidos se você não tem o tanque ou se
/// X8Subtanks.EquipSubtanks está desligado. Clique/Enter = usar o tanque (só se a vida não está cheia e o tanque tem vida).
/// </summary>
public class X8SubtankMenu : MonoBehaviour
{
    public X8SubtankManager manager;
    public Sprite buttonSprite;                          // selectable_subtank.png (18x17)
    public Sprite fillSprite;                            // selectable_subtank_fill.png (4x15)
    public Font font;                                    // opcional (rótulo "TANK")
    public string label = "TANK";
    public AudioClip useClip;                            // som do botão (X8TextureButton.on_press)
    public AudioSource audioSource;
    public Color normalTint = new Color(0.49f, 0.49f, 0.49f, 1f);   // modulate do Godot
    public Color focusTint = Color.white;

    /// <summary>Pause.using_subtank: enquanto um tanque cura, o menu não deve fechar.</summary>
    public bool Using { get; private set; }

    class Slot { public X8SubtankManager.Tank tank; public Button button; public Image icon, fill; }
    readonly List<Slot> slots = new List<Slot>();
    bool built;

    void OnEnable() { Build(); Refresh(); }

    void Build()
    {
        if (built) return;
        built = true;
        if (!manager) manager = FindFirstObjectByType<X8SubtankManager>();
        if (!audioSource) { audioSource = gameObject.GetComponent<AudioSource>(); if (!audioSource) audioSource = gameObject.AddComponent<AudioSource>(); }

        var root = (RectTransform)transform;
        for (int i = 0; i < 4; i++)
        {
            var go = new GameObject("Subtank" + (i + 1), typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(root, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0, 1);
            rt.anchoredPosition = new Vector2(10 + (i % 2) * 22, -(4 + (i / 2) * 22));   // grade do Godot: 22 px entre botões
            rt.sizeDelta = new Vector2(18, 18);

            var img = go.AddComponent<Image>();
            img.sprite = buttonSprite; img.preserveAspect = false;
            var btn = go.AddComponent<Button>();
            var cb = btn.colors; cb.normalColor = normalTint; cb.highlightedColor = focusTint; cb.selectedColor = focusTint;
            cb.pressedColor = focusTint; cb.colorMultiplier = 1f; cb.fadeDuration = 0f; btn.colors = cb;
            btn.targetGraphic = img;

            var fgo = new GameObject("fill", typeof(RectTransform));
            var frt = (RectTransform)fgo.transform;
            frt.SetParent(rt, false);
            frt.anchorMin = frt.anchorMax = frt.pivot = new Vector2(0.5f, 0.5f);
            frt.anchoredPosition = new Vector2(0, 0.5f);
            frt.sizeDelta = new Vector2(4, 15);
            var fill = fgo.AddComponent<Image>();
            fill.sprite = fillSprite; fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Vertical; fill.fillOrigin = (int)Image.OriginVertical.Bottom;
            fill.raycastTarget = false;

            var s = new Slot { button = btn, icon = img, fill = fill };
            slots.Add(s);
            int idx = i;
            btn.onClick.AddListener(() => OnPress(idx));
        }

        {
            var lgo = new GameObject("Label", typeof(RectTransform));
            var lrt = (RectTransform)lgo.transform;
            lrt.SetParent(root, false);
            lrt.anchorMin = lrt.anchorMax = lrt.pivot = new Vector2(0, 1);
            lrt.anchoredPosition = new Vector2(0, -46);
            lrt.sizeDelta = new Vector2(62, 12);
            var t = lgo.AddComponent<Text>();
            t.text = label; t.alignment = TextAnchor.UpperCenter; t.fontSize = 8; t.raycastTarget = false;
            t.font = font != null ? font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.color = new Color(1f, 0.913725f, 0f, 1f);      // amarelo do Godot
        }
    }

    /// <summary>Reatribui os tanques aos botões e mostra só os que você tem (Pause.set_usable_subtanks).</summary>
    public void Refresh()
    {
        if (!built || !manager) return;
        for (int i = 0; i < slots.Count; i++)
        {
            slots[i].tank = i < manager.tanks.Count ? manager.tanks[i] : null;
            bool show = slots[i].tank != null && slots[i].tank.data && X8Subtanks.EquipSubtanks && X8Collectibles.Has(slots[i].tank.Id);
            slots[i].button.gameObject.SetActive(show);
        }
    }

    void Update()
    {
        foreach (var s in slots)
            if (s.button.gameObject.activeSelf && s.tank != null)
                s.fill.fillAmount = s.tank.Capacity > 0 ? Mathf.Clamp01((float)s.tank.currentHealth / s.tank.Capacity) : 0f;   // 18 * inverse_lerp -> razão
    }

    void OnPress(int i)
    {
        var s = slots[i];
        var p = manager ? manager.player : null;
        if (s.tank == null || !p || Using) return;
        if (p.CurrentHealth < p.maxHealth && s.tank.currentHealth > 0)
        {
            if (useClip && audioSource) audioSource.PlayOneShot(useClip);
            if (manager.Use(s.tank.Id)) StartCoroutine(Wait(s.tank));
        }
    }

    System.Collections.IEnumerator Wait(X8SubtankManager.Tank t)
    {
        Using = true;
        while (t.healing) yield return null;
        Using = false;
    }
}
