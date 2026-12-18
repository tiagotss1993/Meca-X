using System.Collections.Generic;
using UnityEngine;

/// <summary>Porte de Command.gd / CommandList.gd / AddVectorCMD.gd / AddCMD.gd: ações desfazíveis das habilidades.</summary>
public abstract class X8Command
{
    public abstract void Execute();
    public abstract void Undo();
}
