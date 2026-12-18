using System.Collections;
using UnityEngine;

/// <summary>
/// Porte de ThunderDancer.gd: raio instantâneo. 1 quadro depois de nascer procura o inimigo mais próximo (tracker),
/// desenha o raio (LineRenderer) até o ponto mais próximo do collider dele e cria o "impacto" (X8ThunderDancerStrike).
/// Dura 0,25 s. Lâmpadas ("Lamp") recebem SendMessage("Energize").
/// </summary>
public class X8ThunderDancer : X8PlayerProjectile
{
    [Header("Thunder Dancer")]
    public X8TargetTracker tracker;
    public LineRenderer line;
    public Texture[] lineTextures;
    public X8ThunderDancerStrike strikePrefab;          // collision_projectile
    public float duration = 0.25f;

    protected override void Awake() { base.Awake(); if (!tracker) tracker = GetComponentInChildren<X8TargetTracker>(); if (!line) line = GetComponentInChildren<LineRenderer>(); }

    protected override void OnSetup()
    {
        if (tracker) { var s = tracker.transform.localScale; s.x = Mathf.Abs(s.x) * direction; tracker.transform.localScale = s; }
        if (line)
        {
            if (lineTextures != null && lineTextures.Length > 0) line.material.mainTexture = lineTextures[Random.Range(0, lineTextures.Length)];
            line.enabled = false; line.useWorldSpace = true;
        }
    }

    protected override void OnUpdate(float dt)
    {
        if (timer > 0.017f && !ending)
        {
            var target = tracker ? tracker.GetClosestTarget() : null;
            if (target)
            {
                Vector2 end = ClosestPointOn(target) + Random.insideUnitCircle * (2f / ppu);
                if (line) { line.enabled = true; line.positionCount = 2; line.SetPosition(0, transform.position); line.SetPosition(1, end); StartCoroutine(FadeLine()); }
                if (strikePrefab)
                {
                    var st = Instantiate(strikePrefab, end, Quaternion.identity, transform);
                    st.Launch(direction, ppu);
                }
                if (target.name.Contains("Lamp")) target.SendMessage("Energize", SendMessageOptions.DontRequireReceiver);
            }
            ending = true;
        }
        if (ending && timer > duration) DestroyProjectile();
    }

    Vector2 ClosestPointOn(Transform target)
    {
        var col = target.GetComponentInParent<Collider2D>() ?? target.GetComponentInChildren<Collider2D>();
        return col ? col.ClosestPoint(transform.position) : (Vector2)target.position;
    }

    IEnumerator FadeLine()
    {
        Color a = new Color(2f, 2f, 2f, 1f), b = new Color(0f, 0.75f, 0.75f, 0.5f), c = new Color(0f, 0f, 0f, 0f);
        float h = duration / 2f;
        for (float t = 0; t < h; t += Time.deltaTime) { SetLine(Color.Lerp(a, b, t / h)); yield return null; }
        for (float t = 0; t < h; t += Time.deltaTime) { SetLine(Color.Lerp(b, c, t / h)); yield return null; }
        SetLine(c);
    }
    void SetLine(Color col) { if (line) { line.startColor = col; line.endColor = col; } }

    protected override void OnHit(float hp) { }          // o raio não some ao acertar
}
