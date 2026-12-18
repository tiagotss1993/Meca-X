using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Porte de Auxiliary Heavy Buster.gd: tiro diagonal (45 graus) criado em par pelo Triple Buster.
/// Velocidade (vx, vy) = +-velocidade/2. O sprite aponta pra direita e gira (nada de flip).
/// </summary>
public class X8AuxHeavyBuster : X8BusterShot
{
    public void SetDiagonal(bool up, int dir, float baseSpeedPx)
    {
        float v = baseSpeedPx / 2f;
        velocityPx = new Vector2(dir * v, up ? -v : v);              // y para baixo
        float godotDeg = up ? (dir > 0 ? -45f : -135f) : (dir > 0 ? 45f : 135f);
        transform.rotation = Quaternion.Euler(0f, 0f, -godotDeg);
    }
    protected override void OnSetup() { }                          // velocidade vem de SetDiagonal
}
