using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Reusable unscaled UI fade, equivalent to Options/CoverScreen.gd.</summary>
[RequireComponent(typeof(CanvasGroup))]
public class PauseCoverScreen : MonoBehaviour
{
    [SerializeField] private GameObject menu;
    [SerializeField] private GameObject background;
    [SerializeField, Min(0f)] private float duration = 0.25f;
    private CanvasGroup group;
    public bool IsTransitioning { get; private set; }

    private void Awake() => group = GetComponent<CanvasGroup>();

    public void FadeIn() => StartFade(true);
    public void FadeOut() => StartFade(false);

    public void SoftFadeOut()
    {
        if (menu == null) return;
        StartCoroutine(SoftFadeRoutine());
    }

    private void StartFade(bool show)
    {
        StopAllCoroutines();
        StartCoroutine(FadeRoutine(show));
    }

    private IEnumerator FadeRoutine(bool show)
    {
        IsTransitioning = true;
        yield return Fade(1f, duration);
        if (menu != null) menu.SetActive(show);
        if (background != null) background.SetActive(show);
        yield return Fade(0f, duration);
        IsTransitioning = false;
    }

    private IEnumerator SoftFadeRoutine()
    {
        IsTransitioning = true;
        yield return Fade(1f, duration * 4f);
        yield return Fade(1f, duration * 4f);
        IsTransitioning = false;
    }

    private IEnumerator Fade(float target, float time)
    {
        float start = group.alpha;
        if (time <= 0f) { group.alpha = target; yield break; }
        float t = 0f;
        while (t < time)
        {
            t += Time.unscaledDeltaTime;
            group.alpha = Mathf.Lerp(start, target, t / time);
            yield return null;
        }
        group.alpha = target;
    }
}
