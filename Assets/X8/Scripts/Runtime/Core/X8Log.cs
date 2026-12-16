using UnityEngine;

/// <summary>Porte de Log.gd: não repete a mesma mensagem seguida.</summary>
public static class X8Log
{
    static string lastMessage, lastCaller;

    public static void Msg(object msg, string caller = null, bool enabled = true)
    {
        if (!enabled) return;
        string m = msg == null ? "" : msg.ToString();
        if (m == lastMessage) return;
        string text = (caller != null && caller != lastCaller) ? caller + ": " + m : "Log: " + m;
        if (caller != null) lastCaller = caller;
        Debug.Log(text);
        lastMessage = m;
    }
}
