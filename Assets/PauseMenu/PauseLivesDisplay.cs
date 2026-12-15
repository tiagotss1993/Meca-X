using TMPro;
using UnityEngine;

/// <summary>Displays the saved player-lives count.</summary>
public class PauseLivesDisplay : MonoBehaviour
{
    [SerializeField] private TMP_Text livesText;
    public void SetLives(int lives)
    {
        if (livesText != null) livesText.text = Mathf.Max(0, lives).ToString();
    }
}
