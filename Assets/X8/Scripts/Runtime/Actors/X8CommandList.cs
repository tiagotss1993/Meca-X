using System.Collections.Generic;
using UnityEngine;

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
