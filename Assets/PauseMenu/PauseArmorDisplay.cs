using UnityEngine;
using UnityEngine.UI;

/// <summary>Displays collected armor parts and marks currently equipped parts.</summary>
public class PauseArmorDisplay : MonoBehaviour
{
    [System.Serializable]
    public class ArmorPart
    {
        public string partId;
        public Image image;
    }

    [SerializeField] private ArmorPart[] parts;
    [SerializeField] private Color unavailableColor = Color.gray;
    [SerializeField] private Color collectedColor = Color.white;

    public void Refresh(string[] collectedParts, string[] equippedParts)
    {
        foreach (ArmorPart part in parts)
        {
            if (part == null || part.image == null) continue;
            bool collected = Contains(collectedParts, part.partId);
            bool equipped = Contains(equippedParts, part.partId);
            part.image.gameObject.SetActive(collected);
            part.image.color = equipped ? collectedColor : unavailableColor;
        }
    }

    private static bool Contains(string[] values, string id)
    {
        if (values == null) return false;
        foreach (string value in values) if (value == id) return true;
        return false;
    }
}
