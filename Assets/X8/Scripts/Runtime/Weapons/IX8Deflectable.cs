using UnityEngine;

/// <summary>Deflectable.gd: escudos/inimigos chamam Deflect() no tiro. BreakGuards = ignora escudo (break_guards).</summary>
public interface IX8Deflectable
{
    void Deflect(GameObject by);
    bool BreakGuards { get; }
}
