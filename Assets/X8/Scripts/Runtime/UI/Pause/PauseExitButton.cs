using System.Collections;
using UnityEngine;
using UnityEngine.Events;

/// <summary>Equivalent of Options/Exit.gd. Wire the stage-select action in the Inspector.</summary>
public class PauseExitButton : MonoBehaviour
{
    [SerializeField] private PauseMenuController menu;
    [SerializeField] private PauseCoverScreen fader;
    [SerializeField] private AudioSource pickSound;
    [SerializeField] private UnityEvent goToStageSelect;
    [SerializeField] private float softFadeDuration = 1f;

    public void OnPress()
    {
        if (menu != null && menu.ButtonsLocked) return;
        if (pickSound != null) pickSound.Play();
        GetComponent<PauseMenuButton>()?.StrongFlash();
        menu?.LockButtons();
        StartCoroutine(ExitRoutine());
    }

    private IEnumerator ExitRoutine()
    {
        if (fader != null) fader.SoftFadeOut();
        // SoftFadeOut in the original is a long fade. Wait in unscaled time
        // because the pause state may have Time.timeScale = 0.
        yield return new WaitForSecondsRealtime(softFadeDuration);
        Time.timeScale = 1f;
        goToStageSelect?.Invoke();
    }
}
