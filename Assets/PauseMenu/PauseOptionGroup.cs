using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

/// <summary>Highlights a group and displays the currently selected option label.</summary>
public class PauseOptionGroup : MonoBehaviour
{
    [SerializeField] private Graphic[] graphicsToTint;
    [SerializeField] private Selectable[] focusGroup;
    [SerializeField] private Text label;
    [SerializeField] private string defaultLabel = "OPTIONS";
    [SerializeField] private Color idleColor = Color.gray;
    [SerializeField] private Color focusedColor = Color.white;
    [SerializeField] private float focusMultiplier = 2f;
    [SerializeField] private float transitionSpeed = 12f;

    private Graphic focusedGraphic;

    private void Update()
    {
        Selectable selected = null;
        if (EventSystem.current != null)
            selected = EventSystem.current.currentSelectedGameObject?.GetComponent<Selectable>();

        bool found = false;
        foreach (Selectable item in focusGroup)
        {
            if (item != null && item == selected)
            {
                found = true;
                if (label != null) label.text = item.gameObject.name;
                break;
            }
        }

        if (!found && label != null) label.text = defaultLabel;
        Color target = found ? focusedColor : idleColor;
        foreach (Graphic graphic in graphicsToTint)
            if (graphic != null)
                graphic.color = Color.Lerp(graphic.color, found ? target * focusMultiplier : target,
                    Time.unscaledDeltaTime * transitionSpeed);
    }
}
