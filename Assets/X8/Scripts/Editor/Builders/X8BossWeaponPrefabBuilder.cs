#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Tools > X8 > Criar prefabs (esqueleto) das armas dos chefes.
/// Cria os prefabs com o componente de comportamento, colliders nos tamanhos do Godot e os filhos de rastreio,
/// e liga em Data/Weapons/*.asset (regularShot/chargedShot). Faltam só o SPRITE/ANIMAÇÃO (importe o png/json do Godot com o importador Aseprite).
/// Camadas: configure depois hitMask (inimigos) e groundMask (cenário) em cada prefab.
/// </summary>
public static class X8BossWeaponPrefabBuilder
{
    const string Dir = "Assets/X8/Prefabs/Weapons/Boss";
    const float P = 1f / 16f;

    [MenuItem("Tools/X8/Criar prefabs das armas dos chefes (esqueleto)")]
    public static void Build()
    {
        Directory.CreateDirectory(Dir);

        // ---- Dark Arrow
        Make("DarkArrow", typeof(X8DarkArrow), true, out var root);
        ConfigCircle(root.GetComponent<CircleCollider2D>(), 7.5f, new Vector2(-2, 0));
        var trk = Child(root, "tracker"); trk.AddComponent<X8TargetTracker>(); trk.transform.localPosition = new Vector3(37 * P, 0, 0); AddCircle(trk, null, 78f, Vector2.zero, true);
        root.GetComponent<X8DarkArrow>().tracker = trk.GetComponent<X8TargetTracker>();
        var dark = Save(root, "DarkArrow");

        // ---- Dark Arrow Charged
        Make("DarkArrowCharged", typeof(X8DarkArrowCharged), false, out var rc);
        ConfigBox(rc.GetComponent<BoxCollider2D>(), new Vector2(28, 150), Vector2.zero);
        var l = Child(rc, "left_tracker"); var lt = l.AddComponent<X8TargetTracker>(); AddBox(l, null, new Vector2(183, 224), new Vector2(-108.5f, 0), true);
        var r = Child(rc, "right_tracker"); var rt = r.AddComponent<X8TargetTracker>(); AddBox(r, null, new Vector2(185, 224), new Vector2(107.5f, 0), true);
        var comp = rc.GetComponent<X8DarkArrowCharged>(); comp.leftTracker = lt; comp.rightTracker = rt;
        var darkC = Save(rc, "DarkArrowCharged");

        // ---- Squeeze Bomb
        Make("SqueezeBomb", typeof(X8SqueezeBomb), false, out var rs);
        ConfigBox(rs.GetComponent<BoxCollider2D>(), new Vector2(24, 24), new Vector2(-1, -1));
        var d = Child(rs, "Deflectable"); var dc = d.AddComponent<X8SqueezeBombDeflectable>(); AddCircle(d, null, 23.1f, Vector2.zero, true);
        dc.bomb = rs.GetComponent<X8SqueezeBomb>();
        var sq = Save(rs, "SqueezeBomb");


        // ---- Thunder Dancer (raio + impacto + rastro do dash)
        Make("ThunderDancer", typeof(X8ThunderDancer), false, out var rt0);
        ConfigBox(rt0.GetComponent<BoxCollider2D>(), new Vector2(4, 4), Vector2.zero);
        var ttr = Child(rt0, "tracker"); ttr.AddComponent<X8TargetTracker>(); AddBox(ttr, null, new Vector2(200, 60), new Vector2(100, 0), true);
        var lineGo = Child(rt0, "line"); var lr = lineGo.AddComponent<LineRenderer>(); lr.widthMultiplier = 0.5f; lr.positionCount = 2; lr.enabled = false;
        lr.material = new Material(Shader.Find("Sprites/Default"));
        var tdc = rt0.GetComponent<X8ThunderDancer>(); tdc.tracker = ttr.GetComponent<X8TargetTracker>(); tdc.line = lr;
        Make("ThunderDancerStrike", typeof(X8ThunderDancerStrike), false, out var rts);
        ConfigBox(rts.GetComponent<BoxCollider2D>(), new Vector2(24, 48), Vector2.zero);
        var strike = Save(rts, "ThunderDancerStrike");
        tdc.strikePrefab = strike.GetComponent<X8ThunderDancerStrike>();
        var thunder = Save(rt0, "ThunderDancer");
        Make("ThunderDancerEnd", typeof(X8ThunderDancerEnd), false, out var rte);
        ConfigBox(rte.GetComponent<BoxCollider2D>(), new Vector2(24, 48), Vector2.zero);
        var thunderEnd = Save(rte, "ThunderDancerEnd");
        Assign("ThunderDancer", thunder, thunderEnd);

        // ---- Blast Launcher
        Make("IntenseExplosion", typeof(X8IntenseExplosion), true, out var rex);
        ConfigCircle(rex.GetComponent<CircleCollider2D>(), 36f, Vector2.zero);
        var expl = Save(rex, "IntenseExplosion");
        Make("BlastLaunch", typeof(X8BlastLaunchProjectile), true, out var rb0);
        ConfigCircle(rb0.GetComponent<CircleCollider2D>(), 5f, Vector2.zero);
        rb0.GetComponent<X8BlastLaunchProjectile>().explosion = expl.GetComponent<X8IntenseExplosion>();
        var blast = Save(rb0, "BlastLaunch");
        Make("BlastLaunchCharged", typeof(X8BlastLaunchCharged), false, out var rbc);
        ConfigBox(rbc.GetComponent<BoxCollider2D>(), new Vector2(40, 14), Vector2.zero);
        rbc.GetComponent<X8BlastLaunchCharged>().explosion = expl.GetComponent<X8IntenseExplosion>();
        var blastC = Save(rbc, "BlastLaunchCharged");
        Assign("BlastLauncher", blast, blastC);

        Assign("DarkArrow", dark, darkC);
        Assign("SqueezeBomb", sq, null);
        AssetDatabase.SaveAssets();
        Debug.Log("X8: prefabs de armas criados em " + Dir + ". Adicione sprite/animação e ajuste hitMask/groundMask.");
    }

    // Projectile exige um Collider2D: ele é criado ANTES do componente de comportamento
    static GameObject Make(string name, System.Type t, bool circle, out GameObject root)
    {
        root = new GameObject(name);
        root.AddComponent<SpriteRenderer>();
        if (circle) root.AddComponent<CircleCollider2D>(); else root.AddComponent<BoxCollider2D>();
        var rb = root.AddComponent<Rigidbody2D>(); rb.bodyType = RigidbodyType2D.Kinematic; rb.gravityScale = 0;
        root.AddComponent(t);
        return root;
    }
    static void ConfigCircle(CircleCollider2D c, float rPx, Vector2 offPx) { c.radius = rPx * P; c.offset = new Vector2(offPx.x, -offPx.y) * P; c.isTrigger = true; }
    static void ConfigBox(BoxCollider2D c, Vector2 sizePx, Vector2 offPx) { c.size = sizePx * P; c.offset = new Vector2(offPx.x, -offPx.y) * P; c.isTrigger = true; }
    static GameObject Child(GameObject p, string n) { var g = new GameObject(n); g.transform.SetParent(p.transform, false); return g; }
    static void AddCircle(GameObject g, string childName, float rPx, Vector2 offPx, bool trig)
    {
        var t = childName != null ? Child(g, childName) : g;
        var c = t.AddComponent<CircleCollider2D>(); c.radius = rPx * P; c.offset = new Vector2(offPx.x, -offPx.y) * P; c.isTrigger = trig;
    }
    static void AddBox(GameObject g, string childName, Vector2 sizePx, Vector2 offPx, bool trig)
    {
        var t = childName != null ? Child(g, childName) : g;
        var c = t.AddComponent<BoxCollider2D>(); c.size = sizePx * P; c.offset = new Vector2(offPx.x, -offPx.y) * P; c.isTrigger = trig;
    }
    static GameObject Save(GameObject root, string name)
    {
        string path = $"{Dir}/{name}.prefab";
        var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
        return prefab;
    }
    static void Assign(string weapon, GameObject regular, GameObject charged)
    {
        var data = AssetDatabase.LoadAssetAtPath<X8WeaponData>($"Assets/X8/Data/Weapons/{weapon}.asset");
        if (!data) { Debug.LogWarning("X8WeaponData não encontrado: " + weapon + " (rode Criar armas dos chefes antes)"); return; }
        data.regularShot = regular.GetComponent<Projectile>();
        if (charged) data.chargedShot = charged.GetComponent<Projectile>();
        EditorUtility.SetDirty(data);
    }
}
#endif
