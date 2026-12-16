using System;
using System.Collections.Generic;

/// <summary>Porte de InputPressCombo.gd: sequência de ações pressionadas dentro de um tempo máximo entre toques.</summary>
[Serializable]
public class X8InputCombo
{
    public string[] inputs;
    public float leeway;

    public X8InputCombo(string[] inputs, float leeway) { this.inputs = inputs; this.leeway = leeway; }

    public bool Matches(List<string> pInputs, List<float> pTimings, float pLeeway, bool facingBack)
    {
        if (pInputs.Count < inputs.Length) return false;
        int start = pInputs.Count - inputs.Length;
        for (int i = 0; i < inputs.Length; i++)
        {
            string typed = pInputs[start + i];
            if (facingBack) typed = X8Tools.FlipInput(typed);
            if (typed != inputs[i]) return false;
        }
        for (int i = 0; i < inputs.Length - 1; i++)
            if (pTimings[start + i + 1] - pTimings[start + i] > pLeeway) return false;
        return true;
    }
}
