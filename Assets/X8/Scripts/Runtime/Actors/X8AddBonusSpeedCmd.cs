using System.Collections.Generic;
using UnityEngine;

/// <summary>AddToVector2CMD: soma um valor (px/s) à velocidade bônus horizontal do ator.</summary>
public class X8AddBonusSpeedCmd : X8Command
{
    readonly X8Actor actor; readonly float value;
    public X8AddBonusSpeedCmd(X8Actor actor, float value) { this.actor = actor; this.value = value; }
    public override void Execute() { actor.bonusVelocity.x += value; }
    public override void Undo() { actor.bonusVelocity.x -= value; }
}
