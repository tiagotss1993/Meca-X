using UnityEngine;

/// <summary>
/// Projétil lançado em leque (usado por X8MultiShotWeapon). Recebe velocidade inicial (px/s, y para baixo)
/// e a rotação visual do sprite ANTES do Launch.
/// </summary>
public class X8MultiShotProjectile : X8PlayerProjectile
{
    [HideInInspector] public Vector2 launchVelocityPx;
    [HideInInspector] public float visualRotationRad;     // rotação (horária, rad) aplicada no sprite

    protected override void OnSetup()
    {
        velocityPx = launchVelocityPx;
        if (rend) rend.transform.localRotation = Quaternion.Euler(0f, 0f, -visualRotationRad * Mathf.Rad2Deg);
    }
}
