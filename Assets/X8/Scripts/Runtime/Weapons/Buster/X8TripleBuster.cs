using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Porte de TripleBuster.gd (carga nível 4 do conjunto Hermes): tiro central + 2 auxiliares diagonais (cima e baixo).
/// </summary>
public class X8TripleBuster : X8BusterShot
{
    public X8AuxHeavyBuster auxiliary;

    protected override void OnSetup()
    {
        base.OnSetup();
        if (!auxiliary) { Debug.LogError("X8TripleBuster: 'auxiliary' não configurado", this); return; }
        for (int i = 0; i < 2; i++)
        {
            var a = Instantiate(auxiliary, transform.position, Quaternion.identity);
            a.Launch(1, ppu);                                       // sem flip: SetDiagonal gira
            a.SetDiagonal(i == 0, direction, speed);
        }
    }
}
