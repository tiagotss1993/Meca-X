using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Shows the armor overlays on the X portrait. Assign each image and feed
/// collected/equipped armor part IDs from the player's armor system.
/// The original Godot shader/material animation is intentionally not recreated here.
/// </summary>
public class PauseXIconDisplay : MonoBehaviour
{
    [System.Serializable]
    public class PartOverlay
    {
        public string partId;
        public Image image;
    }

    [SerializeField] private PartOverlay[] overlays;
    [SerializeField] private Image livesIcon;

    public void Refresh(string[] equippedArmorParts, Material portraitMaterial = null)
    {
        foreach (PartOverlay part in overlays)
        {
            if (part == null || part.image == null) continue;
            part.image.gameObject.SetActive(Contains(equippedArmorParts, part.partId));
        }

        if (portraitMaterial != null && livesIcon != null)
            livesIcon.material = portraitMaterial;
    }

    private static bool Contains(string[] values, string id)
    {
        if (values == null) return false;
        foreach (string value in values) if (value == id) return true;
        return false;
    }
}
