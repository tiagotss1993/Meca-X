using UnityEngine;
using UnityEngine.UI;

/// <summary>Disables an exit/menu option until the required game milestone is reached.</summary>
public class PauseExitDisabler : MonoBehaviour
{
    [SerializeField] private GameObject target;
    [SerializeField] private Selectable selectable;
    [SerializeField] private bool requiredMilestoneCompleted;

    private void Awake() => Apply();

    public void SetMilestoneCompleted(bool completed)
    {
        requiredMilestoneCompleted = completed;
        Apply();
    }

    private void Apply()
    {
        if (target != null) target.SetActive(requiredMilestoneCompleted);
        else if (selectable != null) selectable.interactable = requiredMilestoneCompleted;
    }
}
