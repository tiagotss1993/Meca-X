using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Unity UI conversion of the main behavior in Godot's src/Options/Pause.gd.
/// Attach to a persistent object or the Pause Canvas.
/// </summary>
public class PauseMenuController : MonoBehaviour
{
    [Header("UI")]
    [SerializeField] private GameObject pausePanel;
    [SerializeField] private GameObject background;
    [SerializeField] private CanvasGroup cover;
    [SerializeField] private GameObject keyConfigPanel;
    [SerializeField] private GameObject optionsPanel;
    [SerializeField] private GameObject achievementsPanel;

    [Header("Transition")]
    [SerializeField, Min(0f)] private float fadeDuration = 0.25f;

    [Header("Audio")]
    [SerializeField] private AudioSource choiceAudio;
    [SerializeField] private AudioSource musicAudio;
    [SerializeField, Range(0f, 1f)] private float pausedMusicVolume = 0.5f;

    [Header("Game integration")]
    [Tooltip("Connect these to your game's own save, pause and player-control systems.")]
    [SerializeField] private UnityEvent onPauseStarting;
    [SerializeField] private UnityEvent onPauseStarted;
    [SerializeField] private UnityEvent onPauseEnding;
    [SerializeField] private UnityEvent onPauseEnded;
    [SerializeField] private UnityEvent onSaveRequested;
    [SerializeField] private UnityEvent onGamePaused;
    [SerializeField] private UnityEvent onGameResumed;
    [SerializeField] private UnityEvent onPauseMenuOpened;
    [SerializeField] private UnityEvent onPauseMenuClosed;

    [Header("Rules")]
    [SerializeField] private bool allowPause = true;
    [SerializeField] private bool debuggingMode;
    [SerializeField] private bool endgame;
    [SerializeField] private bool usingSubtank;

    public bool IsPaused { get; private set; }
    public bool IsTransitioning { get; private set; }
    public bool ButtonsLocked { get; private set; }

    public event Action PauseStarting;
    public event Action PauseStarted;
    public event Action PauseEnding;
    public event Action PauseEnded;
    public event Action ButtonsLockedEvent;
    public event Action ButtonsUnlockedEvent;

    private float originalMusicVolume = 1f;
    private Coroutine transitionRoutine;

    private void Awake()
    {
        if (musicAudio != null) originalMusicVolume = musicAudio.volume;

        if (pausePanel != null) pausePanel.SetActive(false);
        if (background != null) background.SetActive(false);
        if (cover != null)
        {
            cover.alpha = 0f;
            cover.blocksRaycasts = false;
            cover.interactable = false;
        }
    }

    private void Update()
    {
        if (Input.GetButtonDown("Cancel"))
            TogglePause();
    }

    public void TogglePause()
    {
        if (usingSubtank || IsTransitioning || !CanPause()) return;
        if (IsPaused) ResumeGame();
        else PauseGame();
    }

    public bool CanPause()
    {
        if (!allowPause || endgame) return false;
        if (debuggingMode) return true;
        return Time.timeScale >= 0f;
    }

    public void PauseGame()
    {
        if (IsPaused || IsTransitioning || !CanPause()) return;
        IsPaused = true;
        onPauseStarting?.Invoke();
        PauseStarting?.Invoke();

        if (musicAudio != null) musicAudio.volume = originalMusicVolume * pausedMusicVolume;
        onPauseMenuOpened?.Invoke();
        onGamePaused?.Invoke();

        if (transitionRoutine != null) StopCoroutine(transitionRoutine);
        transitionRoutine = StartCoroutine(FadeRoutine(true, () =>
        {
            Time.timeScale = 0f;
            UnlockButtons();
            onPauseStarted?.Invoke();
            PauseStarted?.Invoke();
        }));
    }

    public void ResumeGame()
    {
        if (!IsPaused || IsTransitioning) return;
        onPauseEnding?.Invoke();
        PauseEnding?.Invoke();
        LockButtons();
        IsPaused = false;
        onSaveRequested?.Invoke();

        if (transitionRoutine != null) StopCoroutine(transitionRoutine);
        transitionRoutine = StartCoroutine(FadeRoutine(false, () =>
        {
            onPauseMenuClosed?.Invoke();
            Time.timeScale = 1f;
            if (musicAudio != null) musicAudio.volume = originalMusicVolume;
            onGameResumed?.Invoke();
            onPauseEnded?.Invoke();
            PauseEnded?.Invoke();
        }));
    }

    private IEnumerator FadeRoutine(bool opening, Action completed)
    {
        IsTransitioning = true;
        if (cover != null)
        {
            cover.gameObject.SetActive(true);
            cover.blocksRaycasts = true;
            cover.interactable = true;
        }

        yield return FadeTo(1f, fadeDuration);

        if (opening)
        {
            if (pausePanel != null) pausePanel.SetActive(true);
            if (background != null) background.SetActive(true);
        }
        else
        {
            if (pausePanel != null) pausePanel.SetActive(false);
            if (background != null) background.SetActive(false);
        }

        yield return FadeTo(0f, fadeDuration);

        if (cover != null)
        {
            cover.blocksRaycasts = false;
            cover.interactable = false;
        }

        IsTransitioning = false;
        transitionRoutine = null;
        completed?.Invoke();
    }

    private IEnumerator FadeTo(float target, float duration)
    {
        if (cover == null) yield break;
        float start = cover.alpha;
        if (duration <= 0f) { cover.alpha = target; yield break; }

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            cover.alpha = Mathf.Lerp(start, target, elapsed / duration);
            yield return null;
        }
        cover.alpha = target;
    }

    public void LockButtons()
    {
        ButtonsLocked = true;
        ButtonsLockedEvent?.Invoke();
    }

    public void UnlockButtons()
    {
        ButtonsLocked = false;
        ButtonsUnlockedEvent?.Invoke();
    }

    public void SetUsingSubtank(bool value)
    {
        usingSubtank = value;
        if (value) LockButtons();
        else UnlockButtons();
    }

    public void SetEndgame(bool value) => endgame = value;

    public void PlayChoiceSound()
    {
        if (choiceAudio != null) choiceAudio.Play();
    }

    public void OpenKeyConfig()
    {
        OpenSubmenu(keyConfigPanel);
    }

    public void OpenOptions()
    {
        OpenSubmenu(optionsPanel);
    }

    public void OpenAchievements()
    {
        OpenSubmenu(achievementsPanel);
    }

    private void OpenSubmenu(GameObject panel)
    {
        if (panel == null || !IsPaused || ButtonsLocked) return;
        LockButtons();
        panel.SetActive(true);
    }

    public void CloseSubmenu(GameObject panel)
    {
        if (panel != null) panel.SetActive(false);
        UnlockButtons();
    }

    public void LoadScene(string sceneName)
    {
        Time.timeScale = 1f;
        if (!string.IsNullOrWhiteSpace(sceneName))
            SceneManager.LoadScene(sceneName);
    }

    private void OnDisable()
    {
        // Prevent the whole game remaining frozen if this controller is destroyed.
        if (IsPaused) Time.timeScale = 1f;
    }
}
