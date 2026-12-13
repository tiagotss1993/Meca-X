using System.Collections;
using UnityEngine;

/// <summary>
/// Zona que, quando o jogador entra, desativa outra zona de limite depois de um tempo
/// (Levels/Inferno/DisablerLimit.gd). Coloque num trigger com tag/layer do jogador.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class CameraZoneDisabler : MonoBehaviour
{
    public CameraLimitZone limitToDisable;
    public float delay = 0.5f;
    public string playerTag = "Player";

    void Awake() => GetComponent<Collider2D>().isTrigger = true;

    void OnTriggerEnter2D(Collider2D other)
    {
        if (limitToDisable != null && other.CompareTag(playerTag))
            StartCoroutine(DisableAfterDelay());
    }

    IEnumerator DisableAfterDelay()
    {
        yield return new WaitForSeconds(delay);
        limitToDisable.Disable();
    }
}
