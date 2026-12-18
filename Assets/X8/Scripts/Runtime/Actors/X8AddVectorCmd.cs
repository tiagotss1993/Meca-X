using System.Collections.Generic;
using UnityEngine;

/// <summary>AddVectorCMD: desloca a posição LOCAL de um transform. 'adjustPx' no padrão Godot (px, y para baixo).</summary>
public class X8AddVectorCmd : X8Command
{
    readonly Transform target; readonly Vector3 adjust;
    public X8AddVectorCmd(Transform target, Vector2 adjustPx) { this.target = target; adjust = X8Actor.PxToUnity(adjustPx); }
    public override void Execute() { if (target) target.localPosition += adjust; }
    public override void Undo() { if (target) target.localPosition -= adjust; }
}
