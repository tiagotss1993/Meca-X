using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Porte de Popup.gd: aviso que desliza de baixo, fica 3 s e sai. Monte um painel UGUI (RectTransform "popup" com
/// Text title, Text description e Image icon) e arraste nos campos. Só aparece se a config ShowAchievements estiver ligada.
/// </summary>
public class X8AchievementPopup : MonoBehaviour
{
    public RectTransform popup;
    public Text titleText, descriptionText;      // use TMP_Text se preferir (troque o tipo)
    public Image iconImage;
    public AudioSource sound;
    public float shownY, hiddenY = -40f;         // anchoredPosition.y (Godot: 227 fora da tela)
    public int titleLimit = 28, descriptionLimit = 48;

    readonly Queue<X8Achievement> queue = new Queue<X8Achievement>();
    bool showing;

    void OnEnable() { X8Achievements.Unlocked += Enqueue; }
    void OnDisable() { X8Achievements.Unlocked -= Enqueue; }
    void Start() { if (popup) { var p = popup.anchoredPosition; popup.anchoredPosition = new Vector2(p.x, hiddenY); } }

    void Enqueue(X8Achievement a)
    {
        if (!X8Configurations.GetBool("ShowAchievements", true)) return;
        queue.Enqueue(a);
        if (!showing) StartCoroutine(Run());
    }

    IEnumerator Run()
    {
        showing = true;
        while (queue.Count > 0)
        {
            var a = queue.Dequeue();
            titleText.text = X8GameManager.IsCheating() ? "DEBUG" : Cut(a.Title, titleLimit);
            descriptionText.text = Cut(a.Description, descriptionLimit);
            if (iconImage) iconImage.sprite = a.icon;
            if (sound) sound.Play();
            yield return Slide(hiddenY, shownY, 0.5f);
            yield return new WaitForSecondsRealtime(3f);
            yield return Slide(shownY, hiddenY, 0.5f);
        }
        showing = false;
    }

    static string Cut(string s, int max) => s.Length > max ? s.Substring(0, max - 3) + "..." : s;

    IEnumerator Slide(float from, float to, float d)
    {
        for (float t = 0; t < d; t += Time.unscaledDeltaTime)
        {
            var p = popup.anchoredPosition; p.y = Mathf.Lerp(from, to, Mathf.SmoothStep(0, 1, t / d)); popup.anchoredPosition = p; yield return null;
        }
        var q = popup.anchoredPosition; q.y = to; popup.anchoredPosition = q;
    }
}
