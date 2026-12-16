using System;
using System.Collections;
using UnityEngine;

/// <summary>Porte de Tools.gd (utilitários estáticos). Distâncias em unidades Unity (px / 16).</summary>
public static class X8Tools
{
    public const float PPU = 16f;
    public static float PxToUnits(float px) => px / PPU;
    public static Vector2 PxToUnits(Vector2 px) => px / PPU;

    public static bool IsAlmostEqual(float a, float b, float range = 0.1f) => a > b - range && a < b + range;
    public static bool IsBetween(float v, float min, float max) => v >= min && v <= max;
    public static float Distance(float a, float b) => Mathf.Abs(Mathf.Abs(a) - Mathf.Abs(b));

    public static void ToggleEmit(ParticleSystem[] list, bool state)
    {
        foreach (var p in list) { var e = p.emission; e.enabled = state; if (state && !p.isPlaying) p.Play(); }
    }
    public static void Flip(Transform t, int dir)
    {
        var s = t.localScale; s.x = Mathf.Abs(s.x) * (dir < 0 ? -1 : 1); t.localScale = s;
    }

    /// <summary>Direção do ponto até o jogador (get_player_angle: mira ~5 px acima do centro; aqui y-up).</summary>
    public static Vector2 GetPlayerAngle(Vector2 from) =>
        ((X8GameManager.GetPlayerPosition() + new Vector2(0f, 5f / PPU)) - from).normalized;
    public static Vector2 GetAngleBetween(Transform target, Transform tracker) =>
        ((Vector2)(target.position - tracker.position)).normalized;

    public static string FlipInput(string key)
    {
        switch (key)
        {
            case "move_left": return "move_right";
            case "move_right": return "move_left";
            case "move_left_analog": return "move_right_analog";
            case "move_right_analog": return "move_left_analog";
        }
        return key;
    }

    public static string GetReadableTime(float time)
    {
        int m = (int)((time / 60f) % 60f), s = (int)(time % 60f), ms = (int)((time - (int)time) * 100f);
        return $"{m:00}:{s:00}.{ms:00}";
    }
    public static string GetFullReadableTime(float time)
    {
        int h = (int)(time / 3600f), m = (int)((time / 60f) % 60f), s = (int)(time % 60f), ms = (int)((time - (int)time) * 100f);
        return $"{h:00}:{m:00}:{s:00}.{ms:00}";
    }

    // ---- timers (Tools.timer / timer_p / timer_r): em vez de Node Timer, uma corrotina no host ----
    /// <summary>Chama 'action' depois de 'wait' s. ignorePause=true usa tempo real (continua com o jogo pausado).</summary>
    public static Coroutine Timer(MonoBehaviour host, float wait, Action action, bool ignorePause = false)
    {
        return host.StartCoroutine(TimerRoutine(wait, action, ignorePause));
    }
    static IEnumerator TimerRoutine(float wait, Action action, bool ignorePause)
    {
        float t = 0f;
        while (t < wait)
        {
            if (ignorePause) t += Time.unscaledDeltaTime;
            else if (!GamePause.IsPaused) t += Time.deltaTime;
            yield return null;
        }
        action?.Invoke();
    }

    /// <summary>Interpolação (Tools.tween): anima um float de a até b em 'duration' s com SmoothStep (EASE_IN_OUT).</summary>
    public static Coroutine Tween(MonoBehaviour host, float from, float to, float duration, Action<float> setter)
    {
        return host.StartCoroutine(TweenRoutine(from, to, duration, setter));
    }
    static IEnumerator TweenRoutine(float a, float b, float d, Action<float> set)
    {
        float t = 0f;
        while (t < d) { t += Time.deltaTime; set(Mathf.Lerp(a, b, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / d)))); yield return null; }
        set(b);
    }

    /// <summary>Tools.raycast: raio do 'origin' até origin+localTarget, ignorando o próprio collider.</summary>
    public static RaycastHit2D Raycast(GameObject self, Vector2 localTarget, Vector2? start = null, int layerMask = ~0)
    {
        Vector2 s = start ?? (Vector2)self.transform.position;
        var hits = Physics2D.RaycastAll(s, localTarget.normalized, localTarget.magnitude, layerMask);
        foreach (var h in hits) if (h.collider && h.collider.gameObject != self) return h;
        return default;
    }
}
