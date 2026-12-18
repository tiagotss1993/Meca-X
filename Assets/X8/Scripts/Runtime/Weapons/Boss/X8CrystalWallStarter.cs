using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// Porte de CrystalWallStarterProjectile.gd (tiro carregado do CrystalBouncer): anda 100 px/s com gravidade;
/// ao tocar o chão cria a X8CrystalWall e some. Dano 0.
/// </summary>
public class X8CrystalWallStarter : X8PlayerProjectile
{
    public X8CrystalWall wall;
    Collider2D selfCol;

    protected override void Awake() { base.Awake(); selfCol = GetComponent<Collider2D>(); }

    protected override void OnUpdate(float dt)
    {
        velocityPx.x = 100f * direction;
        ProcessGravity(dt);
    }

    protected override void OnHitScenery(Collider2D ground)
    {
        var d = selfCol.Distance(ground);
        if (!d.isValid || d.normal.y < 0.5f) return;                      // só o chão (is_on_floor)
        CreateWall();
        DestroyProjectile();
    }

    void CreateWall()
    {
        if (!wall) { Debug.LogError("X8CrystalWallStarter: 'wall' não configurado", this); return; }
        var pl = X8GameManager.Player;
        int dir = pl ? pl.Facing : direction;
        var w = Instantiate(wall, transform.position, Quaternion.identity);
        w.Launch(dir, ppu);
    }
}
