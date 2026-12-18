using System.Collections;
using UnityEngine;

/// <summary>Porte de rotation_particle_disabler.gd: some durante a rotação de fase e volta no fim.</summary>
public class X8RotationParticleDisabler : MonoBehaviour
{
    ParticleSystem ps; ParticleSystemRenderer psr;
    void Awake() { ps = GetComponent<ParticleSystem>(); psr = GetComponent<ParticleSystemRenderer>(); }
    void OnEnable() { X8GameEvents.StageRotate += OnRotate; X8GameEvents.StageRotateEnd += OnRotateEnd; }
    void OnDisable() { X8GameEvents.StageRotate -= OnRotate; X8GameEvents.StageRotateEnd -= OnRotateEnd; }

    void OnRotate() { StopAllCoroutines(); StartCoroutine(Fade(0f)); if (ps && ps.isEmitting) { ps.Clear(); ps.Play(); } }
    void OnRotateEnd() { StopAllCoroutines(); StartCoroutine(Fade(1f)); }

    IEnumerator Fade(float target)
    {
        if (!psr) yield break;
        var m = psr.material; Color c = m.color; float a0 = c.a;
        for (float t = 0f; t < 0.25f; t += Time.unscaledDeltaTime) { c.a = Mathf.Lerp(a0, target, t / 0.25f); m.color = c; yield return null; }
        c.a = target; m.color = c;
    }
}
