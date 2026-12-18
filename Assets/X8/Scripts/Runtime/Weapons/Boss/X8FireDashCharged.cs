using System;
using UnityEngine;

public class X8FireDashCharged : X8FireDashProjectile
{
    public ParticleSystem explosion;
    public AudioSource wallHit;
    public override void Explode()
    {
        if (fire) { fire.Clear(); fire.Play(); }
        if (explosion) { explosion.Clear(); explosion.Play(); }
        if (wallHit) { wallHit.Play(); wallHit.pitch += 0.12f; }
        X8GameEvents.EmitScreenshake(0.7f);
    }
}
