#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using static X8BuildKit;

/// <summary>
/// Tools > X8 > Criar prefabs do Buster.
/// Cria em Assets/X8/Prefabs/Weapons/Buster: Lemon, IcarusLemon, Medium, Charged, AuxHeavy, Triad e Laser, completos:
/// valores do Godot, colliders, SpriteRenderer + Animator (controller dedicado em Prefabs/Weapons/Animators), AudioSource
/// (fireSound/audioSource), efeito de rebate (deflectEffect, com GridSpriteAnimator), hitEffect (HitBasic/HitBig) e
/// LayerMasks (hitMask = Ground+Hit, groundMask = Ground). Pode ser rodado de novo a qualquer momento.
/// Depois use Tools > X8 > Ligar armas no Player selecionado para atribuir shotPrefabs / hermesShots / icarusShots / AltFire.
/// </summary>
public static class X8BusterPrefabBuilder
{
    public const string Dir = "Assets/X8/Prefabs/Weapons/Buster";
    const string FxDir = Dir + "/Effects";
    static readonly string[] Pref = { "/Buster/", "/Projectiles/" };

    static readonly string[] Sheets =
    {
        "lemon", "icarus_lemon", "medium_shot", "heavy_shot", "Triad_Charged_Buster__animatedSprite", "laser_shot", "laser_beam",
    };

    [MenuItem("Tools/X8/Criar prefabs do Buster")]
    public static void Build()
    {
        BeginReport();
        PrepareSheets(Sheets);
        EnsureFolder(Dir); EnsureFolder(FxDir);

        var hitBasic = PrefabByName("HitBasic", "/Effects/");
        var hitBig = PrefabByName("HitBig", "/Effects/");
        if (!hitBasic) Miss("prefab HitBasic (Prefabs/Effects)");
        if (!hitBig) Miss("prefab HitBig (Prefabs/Effects)");

        // efeitos de rebate (deflect_particle: grade de quadros) -> GridSpriteAnimator
        var dLemon = Deflect("LemonDeflect", "Lemon__deflect_particle", 3, 2);
        var dIcarus = Deflect("IcarusLemonDeflect", "Icarus_Lemon__deflect_particle", 2, 2);
        var dMedium = Deflect("MediumDeflect", "Medium_Buster__deflect_particle", 3, 3);
        var dCharged = Deflect("ChargedDeflect", "Charged_Buster__deflect_particle", 3, 3);
        var dAux = Deflect("AuxHeavyDeflect", "Auxiliary_Heavy_Buster__deflect_particle", 3, 3);
        var dTriad = Deflect("TriadDeflect", "Triad_Charged_Buster__deflect_particle", 3, 3);

        //                  nome            sheet           estado  collider px          off px          vel   dano  boss  fraq  pierce defl  fora
        var lemon = Shot("Lemon",       "lemon",        "default", new Vector2(30, 22), new Vector2(1, 0), 360f, 1f,  1f,    1f, false, true,  0.2f, hitBasic, dLemon, null, true);
                var icarus = Shot("IcarusLemon", "icarus_lemon", "default", new Vector2(30, 26), new Vector2(1, 0), 360f, 4f, 1.15f, 3f, false, true,  0.2f, hitBasic, dIcarus);
        var medium = Shot("Medium",     "medium_shot",  "loop",    new Vector2(30, 32), new Vector2(1, 0), 360f, 5f,  5f,   10f, true,  true,  0.4f, hitBasic, dMedium);
        var charged = Shot("Charged",   "heavy_shot",   "default", new Vector2(34, 36), new Vector2(3, 0), 420f, 10f, 10f,  15f, true,  false, 0.4f, hitBig, dCharged);
        var aux = Shot("AuxHeavy",      "heavy_shot",   "default", new Vector2(34, 38), new Vector2(3, 0), 350f, 10f, 5f,   20f, true,  false, 0.4f, hitBig, dAux, typeof(X8AuxHeavyBuster));
        var triad = Shot("Triad", "Triad_Charged_Buster__animatedSprite", "default", new Vector2(46, 38), new Vector2(9, 0), 350f, 15f, 12f, 20f, true, false, 0.6f, hitBig, dTriad, typeof(X8TripleBuster));
        var tb = triad.GetComponent<X8TripleBuster>(); tb.auxiliary = aux.GetComponent<X8AuxHeavyBuster>(); EditorUtility.SetDirty(tb);

        // sons que o Godot tem DENTRO do prefab (os outros tiros são tocados pelo Player)
        SetSound(icarus, "IcarusLemon", "MEDIUM_SHOT2");

        // ---- Laser
        var go = new GameObject("Laser");
        go.AddComponent<SpriteRenderer>();
        var bc = go.AddComponent<BoxCollider2D>(); Box(bc, new Vector2(703, 34), new Vector2(313.5f, 0));
        var rb = go.AddComponent<Rigidbody2D>(); rb.bodyType = RigidbodyType2D.Kinematic; rb.gravityScale = 0;
        var l = go.AddComponent<X8LaserBuster>(); l.damage = 2f; l.popInTime = 0f;
        Visual(go, "Laser", "laser_shot", "loop", 4, Pref);
        var beam = Child(go, "line"); LocalPx(beam, 352.5f, 1f); beam.transform.localScale = new Vector3(19.5313f, 1f, 1f);
        l.beamAnimator = Visual(beam, "Laser_line", "laser_beam", "loop", 4, Pref);
        l.audioSource = Audio(go, "point", null);
        l.fireSound = Clip("LASER_BEAM_MIX");
        l.hitMask = HitMask; l.groundMask = GroundMask;
        PrefabUtility.SaveAsPrefabAsset(go, Dir + "/Laser.prefab"); Object.DestroyImmediate(go);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        EndReport("prefabs do Buster");
    }

    static GameObject Shot(string name, string sheet, string state, Vector2 sizePx, Vector2 offPx, float speedPx, float dmg, float dmgBoss, float dmgWeak,
                           bool pierce, bool deflectable, float outside, GameObject hit, GameObject deflect, System.Type type = null, bool randomFirst = false)
    {
        var go = new GameObject(name);
        go.AddComponent<SpriteRenderer>();
        var bc = go.AddComponent<BoxCollider2D>(); Box(bc, sizePx, offPx);
        var rb = go.AddComponent<Rigidbody2D>(); rb.bodyType = RigidbodyType2D.Kinematic; rb.gravityScale = 0;
        var s = (X8BusterShot)go.AddComponent(type ?? typeof(X8BusterShot));
        s.speed = speedPx; s.damage = dmg; s.damageToBosses = dmgBoss; s.damageToWeakness = dmgWeak;
        s.pierceKills = pierce; s.deflectable = deflectable; s.timeOutsideScreen = outside;
        s.popInTime = name == "Lemon" ? 0.016f : 0.048f;
        s.randomizeFirstFrame = randomFirst;
        if (hit) s.hitEffect = hit;
        if (deflect) s.deflectEffect = deflect;
        Visual(go, name, sheet, state, 6, Pref);
        s.hitMask = HitMask; s.groundMask = GroundMask;
        return Save(go, Dir, name);
    }

    static void SetSound(GameObject prefab, string name, string clip)
    {
        string path = Dir + "/" + name + ".prefab";
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var s = root.GetComponent<X8BusterShot>();
            s.audioSource = Audio(root, "audio", null);
            s.fireSound = Clip(clip);
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    static GameObject Deflect(string name, string texName, int h, int v)
    {
        var tex = Tex(texName, true, Pref);
        if (!tex) return null;
        var go = new GameObject(name);
        var sr = go.AddComponent<SpriteRenderer>(); sr.sortingOrder = 60;
        var a = go.AddComponent<GridSpriteAnimator>();
        a.texture = tex; a.hframes = h; a.vframes = v; a.fps = 32f; a.loop = false; a.destroyOnEnd = true; a.pixelsPerUnit = 16f;
        return Save(go, FxDir, name);
    }
}
#endif
