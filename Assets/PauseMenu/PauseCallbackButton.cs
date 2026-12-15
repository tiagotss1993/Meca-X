using UnityEngine;
using UnityEngine.Events;

/// <summary>Connect Button.onClick to InvokeCallback or to a public action method.</summary>
public class PauseCallbackButton : MonoBehaviour
{
    [SerializeField] private PauseMenuController menu;
    [SerializeField] private UnityEvent callback;

    public void InvokeCallback()
    {
        if (menu != null && menu.ButtonsLocked) return;
        GetComponent<PauseMenuButton>()?.StrongFlash();
        callback?.Invoke();
    }

    public void Resume() => menu?.ResumeGame();
    public void OpenKeyConfig() => menu?.OpenKeyConfig();
    public void OpenOptions() => menu?.OpenOptions();
    public void OpenAchievements() => menu?.OpenAchievements();
}
