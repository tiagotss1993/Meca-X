using UnityEngine;
using UnityEngine.UI;

/// <summary>Shows unlocked weapon entries and remembers the selected weapon UI element.</summary>
public class PauseWeaponsPanel : MonoBehaviour
{
    [SerializeField] private PauseWeaponSlot[] weapons;
    [SerializeField] private int defaultWeaponIndex;
    private PauseWeaponSlot chosenWeapon;

    public void Refresh(string currentWeaponId, string[] unlockedWeaponIds, bool hasIcarusFullArmor, bool hasHermesFullArmor)
    {
        foreach (PauseWeaponSlot slot in weapons)
        {
            if (slot == null) continue;
            bool visible = slot.IsDefaultWeapon || Contains(unlockedWeaponIds, slot.WeaponId);
            if (slot.WeaponId == "Giga Impact") visible = hasIcarusFullArmor;
            if (slot.WeaponId == "X Drive") visible = hasHermesFullArmor;
            slot.gameObject.SetActive(visible);
            if (slot.WeaponId == currentWeaponId) chosenWeapon = slot;
        }

        if (chosenWeapon == null && weapons.Length > defaultWeaponIndex)
            chosenWeapon = weapons[defaultWeaponIndex];

        if (chosenWeapon != null) chosenWeapon.SelectSilently();
    }

    public void Choose(PauseWeaponSlot slot)
    {
        if (slot == null) return;
        chosenWeapon = slot;
        slot.EquipRequested?.Invoke(slot.WeaponId);
    }

    private static bool Contains(string[] values, string value)
    {
        if (values == null) return false;
        foreach (string item in values) if (item == value) return true;
        return false;
    }
}
