using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;

/// <summary>
/// UI representation of one subtank. Wire CanUse/Use to the game's player/inventory system.
/// </summary>
public class PauseSubtankSlot : MonoBehaviour
{
    [SerializeField] private Image meter;
    [SerializeField] private Button button;
    [SerializeField] private int subtankId;
    [SerializeField] private int capacity = 18;
    [SerializeField] private UnityEvent<int> useSubtank;
    [SerializeField] private UnityEvent onUsing;
    [SerializeField] private UnityEvent onFinished;
    [SerializeField] private bool collected;
    [SerializeField] private bool subtanksEnabled = true;

    public int SubtankId => subtankId;
    public int StoredHealth { get; private set; }
    public bool IsUsable { get; private set; }

    private void Awake()
    {
        if (button != null) button.onClick.AddListener(Use);
        Refresh();
    }

    public void Configure(bool hasBeenCollected, bool enabled, int storedHealth)
    {
        collected = hasBeenCollected;
        subtanksEnabled = enabled;
        StoredHealth = Mathf.Clamp(storedHealth, 0, capacity);
        Refresh();
    }

    public void SetStoredHealth(int value)
    {
        StoredHealth = Mathf.Clamp(value, 0, capacity);
        Refresh();
    }

    public void SetUsable(bool playerNeedsHealth)
    {
        IsUsable = collected && subtanksEnabled && playerNeedsHealth && StoredHealth > 0;
        Refresh();
    }

    public void Use()
    {
        if (!IsUsable) return;
        onUsing?.Invoke();
        useSubtank?.Invoke(subtankId);
        // The game should call CompleteUse after its healing operation finishes.
    }

    public void CompleteUse(int remainingStoredHealth)
    {
        StoredHealth = Mathf.Clamp(remainingStoredHealth, 0, capacity);
        onFinished?.Invoke();
        Refresh();
    }

    private void Refresh()
    {
        if (meter != null) meter.fillAmount = capacity <= 0 ? 0f : (float)StoredHealth / capacity;
        if (button != null) button.interactable = IsUsable;
        gameObject.SetActive(collected && subtanksEnabled);
    }
}
