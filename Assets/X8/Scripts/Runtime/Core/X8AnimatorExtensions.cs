using UnityEngine;

/// <summary>
/// Animator.Play(0, 0, t) NÃO toca o estado padrão (0 não é um hash de estado: o Unity avisa "State could not be found").
/// PlayDefault reinicia o Animator e toca o estado padrão do controller a partir de 'normalizedTime'.
/// </summary>
public static class X8AnimatorExtensions
{
    public static void PlayDefault(this Animator a, float normalizedTime = 0f)
    {
        if (a == null || !a.isActiveAndEnabled || a.runtimeAnimatorController == null) return;
        a.Rebind();
        a.Update(0f);
        a.Play(a.GetCurrentAnimatorStateInfo(0).fullPathHash, 0, normalizedTime);
    }
}
