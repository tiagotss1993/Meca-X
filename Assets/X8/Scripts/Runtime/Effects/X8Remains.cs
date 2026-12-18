using System.Collections;
using UnityEngine;

/// <summary>Porte de Remains.gd: emite os restos e se destrói em 2 s.</summary>
public class X8Remains : MonoBehaviour
{
    public ParticleSystem remains;       // "remains_particles"
    public void StartRemains()
    {
        var self = GetComponent<ParticleSystem>(); if (self) self.Play();
        if (remains) remains.Play();
        Destroy(gameObject, 2f);
    }
}
