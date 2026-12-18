using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Porte de platform.gd: o míssil carregado vira plataforma em que o X "surfa". Coloque num filho com um collider SÓLIDO
/// ('solid') e dois triggers: 'insideArea' (corpo do míssil) e 'surfZone' (faixa acima). Sólido só quando o X está na zona
/// de surf e NÃO dentro do míssil. Dá a conquista SURFEDONMISSILE após 6 s.
/// </summary>
public class X8BlastPlatform : MonoBehaviour
{
    public Collider2D solid;
    public LayerMask playerMask;
    public X8PlatformTrigger insideArea, surfZone;
    bool inside, inSurf;
    Coroutine achievementRoutine;

    void Awake()
    {
        if (solid) solid.enabled = false;
        if (insideArea) { insideArea.playerMask = playerMask; insideArea.Entered += () => { inside = true; Refresh(); }; insideArea.Exited += () => { inside = false; Refresh(); }; }
        if (surfZone) { surfZone.playerMask = playerMask; surfZone.Entered += () => { inSurf = true; Refresh(); }; surfZone.Exited += () => { inSurf = false; Refresh(); }; }
    }

    void Refresh()
    {
        if (inSurf && !inside)
        {
            if (solid) solid.enabled = true;
            if (achievementRoutine == null) achievementRoutine = StartCoroutine(Achievement());
        }
        else
        {
            if (solid) solid.enabled = false;
            if (achievementRoutine != null) { StopCoroutine(achievementRoutine); achievementRoutine = null; }
        }
    }

    IEnumerator Achievement() { yield return new WaitForSeconds(6f); X8Achievements.Unlock("SURFEDONMISSILE"); }
}
