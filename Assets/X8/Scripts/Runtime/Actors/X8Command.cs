using System.Collections.Generic;
using UnityEngine;

/// <summary>Porte de Command.gd / CommandList.gd / AddVectorCMD.gd / AddCMD.gd: ações desfazíveis das habilidades.</summary>
public abstract class X8Command
{
    public abstract void Execute();
    public abstract void Undo();
}

public class X8CommandList
{
    readonly List<X8Command> commands = new List<X8Command>();
    readonly List<X8Command> executed = new List<X8Command>();

    public void Clear() { commands.Clear(); executed.Clear(); }
    public void Add(X8Command c) => commands.Add(c);
    public void Remove(X8Command c) => commands.Remove(c);

    public void ExecuteAll()
    {
        foreach (var c in commands) { c.Execute(); executed.Add(c); }
        commands.Clear();
    }

    public void UndoLast()
    {
        if (executed.Count == 0) return;
        var c = executed[executed.Count - 1]; c.Undo(); executed.RemoveAt(executed.Count - 1);
    }

    public void UndoAll()
    {
        if (executed.Count == 0) return;
        foreach (var c in executed) c.Undo();
        Clear();
    }
}

/// <summary>AddVectorCMD: desloca a posição LOCAL de um transform. 'adjustPx' no padrão Godot (px, y para baixo).</summary>
public class X8AddVectorCmd : X8Command
{
    readonly Transform target; readonly Vector3 adjust;
    public X8AddVectorCmd(Transform target, Vector2 adjustPx) { this.target = target; adjust = X8Actor.PxToUnity(adjustPx); }
    public override void Execute() { if (target) target.localPosition += adjust; }
    public override void Undo() { if (target) target.localPosition -= adjust; }
}

/// <summary>AddToVector2CMD: soma um valor (px/s) à velocidade bônus horizontal do ator.</summary>
public class X8AddBonusSpeedCmd : X8Command
{
    readonly X8Actor actor; readonly float value;
    public X8AddBonusSpeedCmd(X8Actor actor, float value) { this.actor = actor; this.value = value; }
    public override void Execute() { actor.bonusVelocity.x += value; }
    public override void Undo() { actor.bonusVelocity.x -= value; }
}
