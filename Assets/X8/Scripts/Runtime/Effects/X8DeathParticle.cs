using System.Collections;
using UnityEngine;

/// <summary>Porte de "Player Death.gd" (XDeathParticle): duas rodadas de partículas, a 2ª 0,45 s depois.</summary>
public class X8DeathParticle : MonoBehaviour
{
    public ParticleSystem[] firstRound, secondRound;
    public float secondRoundDelay = 0.45f;
    float delay;

    public void Emit()
    {
        foreach (var p in firstRound) p.Play();
        delay = secondRoundDelay;
    }

    void Update()
    {
        if (delay > 0f) { delay -= Time.deltaTime; if (delay <= 0f) { foreach (var p in secondRound) p.Play(); delay = 0f; } }
    }
}
