using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using TMPro;

/// <summary>UI for one weapon. Connect EquipRequested to the player's weapon system.</summary>
public class PauseWeaponSlot : MonoBehaviour
{
    [SerializeField] private string weaponId;
    [SerializeField] private bool isDefaultWeapon;
    [SerializeField] private Image icon;
    [SerializeField] private Image ammoFill;
    [SerializeField] private TMP_Text weaponName;
    [SerializeField] private Button button;
    [SerializeField] private UnityEvent<string> equipRequested;

    public string WeaponId => weaponId;
    public bool IsDefaultWeapon => isDefaultWeapon;
    public UnityEvent<string> EquipRequested => equipRequested;

    private void Awake()
    {
        if (button != null) button.onClick.AddListener(() => equipRequested?.Invoke(weaponId));
    }

    public void Setup(string displayName, Sprite sprite)
    {
        if (weaponName != null) weaponName.text = displayName;
        if (icon != null) icon.sprite = sprite;
    }

    public void SetAmmo(float current, float maximum)
    {
        if (ammoFill != null) ammoFill.fillAmount = maximum <= 0f ? 0f : Mathf.Clamp01(current / maximum);
    }

    public void SelectSilently()
    {
        if (button != null) button.Select();
    }
}
