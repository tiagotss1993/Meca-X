using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Visual focus/press behavior corresponding to Options/Button.gd.</summary>
[RequireComponent(typeof(Selectable))]
public class PauseMenuButton : MonoBehaviour, ISelectHandler, IDeselectHandler, IPointerEnterHandler
{
    [SerializeField] private PauseMenuController menu;
    [SerializeField] private Graphic targetGraphic;
    [SerializeField] private Color idleColor = Color.gray;
    [SerializeField] private Color focusColor = Color.white;
    [SerializeField, Min(0f)] private float transitionDuration = 0.1f;
    [SerializeField] private float focusMultiplier = 2f;
    [SerializeField] private float pressMultiplier = 3f;

    private Selectable selectable;
    private Coroutine animationRoutine;
    private bool silent;

    private void Awake()
    {
        selectable = GetComponent<Selectable>();
        if (targetGraphic == null) targetGraphic = GetComponent<Graphic>();
    }

    private void OnEnable()
    {
        if (menu != null)
        {
            menu.ButtonsLockedEvent += DisableSelection;
            menu.ButtonsUnlockedEvent += EnableSelection;
        }
    }

    private void OnDisable()
    {
        if (menu != null)
        {
            menu.ButtonsLockedEvent -= DisableSelection;
            menu.ButtonsUnlockedEvent -= EnableSelection;
        }
    }

    public void OnSelect(BaseEventData eventData)
    {
        if (selectable != null && !selectable.interactable) return;
        PlaySound();
        Flash(focusColor * focusMultiplier);
    }

    public void OnDeselect(BaseEventData eventData) => AnimateTo(idleColor);

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (selectable != null && selectable.interactable)
            EventSystem.current?.SetSelectedGameObject(gameObject);
    }

    public void PlaySound()
    {
        if (!silent && menu != null) menu.PlayChoiceSound();
        silent = false;
    }

    public void SilentSelect()
    {
        silent = true;
        EventSystem.current?.SetSelectedGameObject(gameObject);
    }

    public void StrongFlash() => Flash(focusColor * pressMultiplier);

    private void Flash(Color from)
    {
        if (targetGraphic == null) return;
        if (animationRoutine != null) StopCoroutine(animationRoutine);
        animationRoutine = StartCoroutine(ColorRoutine(from, focusColor, 0.35f));
    }

    private void AnimateTo(Color color)
    {
        if (targetGraphic == null) return;
        if (animationRoutine != null) StopCoroutine(animationRoutine);
        animationRoutine = StartCoroutine(ColorRoutine(targetGraphic.color, color, transitionDuration));
    }

    private IEnumerator ColorRoutine(Color from, Color to, float duration)
    {
        if (targetGraphic == null) yield break;
        if (duration <= 0f) { targetGraphic.color = to; yield break; }
        float t = 0f;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            targetGraphic.color = Color.Lerp(from, to, t / duration);
            yield return null;
        }
        targetGraphic.color = to;
    }

    public void DisableSelection()
    {
        if (selectable != null) selectable.interactable = false;
    }

    public void EnableSelection()
    {
        if (selectable != null) selectable.interactable = true;
    }
}
