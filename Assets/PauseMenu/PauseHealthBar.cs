using UnityEngine;
using UnityEngine.UI;

/// <summary>Updates the pause screen health bar and adjusts its width for health upgrades.</summary>
public class PauseHealthBar : MonoBehaviour
{
    [SerializeField] private Image currentFill;
    [SerializeField] private RectTransform barRect;
    [SerializeField] private float baseWidth = 32f;
    [SerializeField] private float widthPerHealthUpgrade = 2f;
    [SerializeField] private float originalMaxHealth = 16f;

    public void Refresh(float currentHealth, float maxHealth)
    {
        if (currentFill != null)
            currentFill.fillAmount = maxHealth <= 0f ? 0f : Mathf.Clamp01(currentHealth / maxHealth);

        if (barRect != null)
        {
            float extra = Mathf.Max(0f, maxHealth - originalMaxHealth);
            barRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,
                baseWidth + extra * widthPerHealthUpgrade);
        }
    }
}
