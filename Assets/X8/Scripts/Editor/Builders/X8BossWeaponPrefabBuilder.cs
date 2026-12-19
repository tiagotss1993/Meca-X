#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static X8BuildKit;

/// <summary>
/// Tools > X8 > Criar prefabs das armas dos chefes.
/// Recria TODOS os prefabs em Assets/X8/Prefabs/Weapons/Boss, já completos:
///   - colliders nos tamanhos do Godot, Rigidbody2D cinemático e os componentes de comportamento;
///   - SpriteRenderer + Animator com um Animator Controller dedicado (Prefabs/Weapons/Animators/*.controller),
///     feito a partir das animações importadas (.anim) de cada sprite sheet;
///   - todos os AudioSource (campos do script) criados e com o AudioClip certo;
///   - LayerMasks: hitMask = Ground+Hit, groundMask = Ground, playerMask = Player (e targetMask dos trackers = Hit);
///   - links regularShot/chargedShot nos Data/Weapons/*.asset (via X8WeaponAssetBuilder).
/// Pode rodar quantas vezes quiser (ex.: depois de mudar um script): os prefabs e controllers são sobrescritos no mesmo
/// caminho, então as referências existentes não quebram. O que faltar no projeto aparece num relatório no Console.
/// </summary>
public static class X8BossWeaponPrefabBuilder
{
    public const string Dir = "Assets/X8/Prefabs/Weapons/Boss";
    static readonly string[] Fx = { "/Effects/" };

    static readonly string[] Sheets =
    {
        "DarkArrow__animatedSprite", "DarkArrowCharged__animatedSprite", "squeeze_bomb",
        "ThunderDancer__animatedSprite", "ThunderDancer__animatedSprite2", "ThunderDancerCharged__animatedSprite",
        "ThunderDancerCharged__flash", "ThunderDancerEnd__animatedSprite",
        "blast_launcher", "big_explosion",
        "DriftDiamond__animatedSprite", "DriftDiamondCharged__animatedSprite", "DriftShoryuken__animatedSprite", "IcePlatform__animatedSprite",
        "CrystalBouncer__animatedSprite", "crystalwall", "CrystalWallStarterProjectile__animatedSprite",
        "optic_shield", "optic_laser", "optic_laser_mid",
        "FireDash__animatedSprite", "FireDashCharged__animatedSprite",
        "gigacrash", "CrashIllusion__flash", "boss_intro_bg",
    };

    [MenuItem("Tools/X8/Criar prefabs das armas dos chefes")]
    public static void Build()
    {
        BeginReport();
        PrepareSheets(Sheets);
        EnsureFolder(Dir);

        // ================================================================ Dark Arrow
        var r = Make("DarkArrow", typeof(X8DarkArrow), true);
        Circle(r.GetComponent<CircleCollider2D>(), 7.5f, new Vector2(-2, 0));
        Visual(r, "DarkArrow", "DarkArrow__animatedSprite", "default");
        var trk = Tracker(r, "tracker"); LocalPx(trk, 37, 0); AddCircle(trk, 78f, Vector2.zero);
        r.GetComponent<X8DarkArrow>().tracker = trk.GetComponent<X8TargetTracker>();
        var dark = Done(r, "DarkArrow");

        r = Make("DarkArrowCharged", typeof(X8DarkArrowCharged), false);
        Box(r.GetComponent<BoxCollider2D>(), new Vector2(28, 150), Vector2.zero);
        Visual(r, "DarkArrowCharged", "DarkArrowCharged__animatedSprite", "default");
        var lt = Tracker(r, "left_tracker"); AddBox(lt, new Vector2(183, 224), new Vector2(-108.5f, 0));
        var rt = Tracker(r, "right_tracker"); AddBox(rt, new Vector2(185, 224), new Vector2(107.5f, 0));
        var dac = r.GetComponent<X8DarkArrowCharged>(); dac.leftTracker = lt.GetComponent<X8TargetTracker>(); dac.rightTracker = rt.GetComponent<X8TargetTracker>();
        var darkC = Done(r, "DarkArrowCharged");

        // ================================================================ Squeeze Bomb
        r = Make("SqueezeBomb", typeof(X8SqueezeBomb), false);
        Box(r.GetComponent<BoxCollider2D>(), new Vector2(24, 24), new Vector2(-1, -1));
        Visual(r, "SqueezeBomb", "squeeze_bomb", "idle");
        var sb = r.GetComponent<X8SqueezeBomb>();
        sb.pointSound = Audio(r, "point", "Antonion - BoxPrepare");
        sb.loopSound = Audio(r, "sound", "Rooster - Explosion");
        var d = Child(r, "Deflectable"); var dc = d.AddComponent<X8SqueezeBombDeflectable>(); AddCircle(d, 23.1f, Vector2.zero);
        dc.bomb = sb;
        var squeeze = Done(r, "SqueezeBomb");

        // ================================================================ Thunder Dancer
        r = Make("ThunderDancerStrike", typeof(X8ThunderDancerStrike), false);
        Box(r.GetComponent<BoxCollider2D>(), new Vector2(24, 48), Vector2.zero);
        Visual(r, "ThunderDancerStrike", "ThunderDancerCharged__animatedSprite", "default");
        Visual(Child(r, "flash"), "ThunderDancerStrike_flash", "ThunderDancerCharged__flash", "default", 7);
        var strike = Done(r, "ThunderDancerStrike");

        r = Make("ThunderDancer", typeof(X8ThunderDancer), false);
        Box(r.GetComponent<BoxCollider2D>(), new Vector2(4, 4), Vector2.zero);
        Visual(r, "ThunderDancer", "ThunderDancer__animatedSprite", "default");
        Visual(Child(r, "animatedSprite2"), "ThunderDancer_2", "ThunderDancer__animatedSprite2", "default", 7);
        var ttr = Tracker(r, "tracker"); AddBox(ttr, new Vector2(200, 60), new Vector2(100, 0));
        var lineGo = Child(r, "line"); var lr = lineGo.AddComponent<LineRenderer>();
        lr.widthMultiplier = 0.5f; lr.positionCount = 2; lr.enabled = false; lr.sortingOrder = 8; lr.material = SpriteMaterial("ThunderLine");
        var td = r.GetComponent<X8ThunderDancer>();
        td.tracker = ttr.GetComponent<X8TargetTracker>(); td.line = lr; td.strikePrefab = strike.GetComponent<X8ThunderDancerStrike>();
        var lines = new List<Texture>();
        for (int i = 1; i <= 4; i++) { var t = Tex("thunderline" + i, false); if (t) lines.Add(t); }
        if (lines.Count == 0) Miss("texturas thunderline1..4 (X8ThunderDancer.lineTextures)");
        td.lineTextures = lines.ToArray();
        var thunder = Done(r, "ThunderDancer");

        r = Make("ThunderDancerEnd", typeof(X8ThunderDancerEnd), false);
        Box(r.GetComponent<BoxCollider2D>(), new Vector2(24, 48), Vector2.zero);
        Visual(r, "ThunderDancerEnd", "ThunderDancerEnd__animatedSprite", "default");
        var thunderEnd = Done(r, "ThunderDancerEnd");

        // ================================================================ Blast Launcher
        r = Make("IntenseExplosion", typeof(X8IntenseExplosion), true);
        Circle(r.GetComponent<CircleCollider2D>(), 36f, Vector2.zero);
        Visual(r, "IntenseExplosion", "big_explosion", "intro", 8, Fx);
        r.GetComponent<X8IntenseExplosion>().sound = Audio(r, "sound", "Rooster - Explosion");
        var expl = Done(r, "IntenseExplosion");

        r = Make("BlastLaunch", typeof(X8BlastLaunchProjectile), true);
        Circle(r.GetComponent<CircleCollider2D>(), 5f, Vector2.zero);
        Visual(r, "BlastLaunch", "blast_launcher", "blast");
        var bl = r.GetComponent<X8BlastLaunchProjectile>();
        bl.explosion = expl.GetComponent<X8IntenseExplosion>();
        bl.bounceSound = Audio(r, "sound", "BlastLaunch - Bounce");
        var blast = Done(r, "BlastLaunch");

        r = Make("BlastLaunchCharged", typeof(X8BlastLaunchCharged), false);
        Box(r.GetComponent<BoxCollider2D>(), new Vector2(40, 14), Vector2.zero);
        Visual(r, "BlastLaunchCharged", "blast_launcher", "missile");
        r.GetComponent<X8BlastLaunchCharged>().explosion = expl.GetComponent<X8IntenseExplosion>();
        var blastC = Done(r, "BlastLaunchCharged");

        // ================================================================ Drift Diamond
        r = Make("DriftDiamond", typeof(X8DriftDiamond), false);
        Box(r.GetComponent<BoxCollider2D>(), new Vector2(8, 8), Vector2.zero);
        Visual(r, "DriftDiamond", "DriftDiamond__animatedSprite", "default");
        var drift = Done(r, "DriftDiamond");

        r = Make("DriftShoryuken", typeof(X8DriftShoryuken), false);
        Box(r.GetComponent<BoxCollider2D>(), new Vector2(41, 62), Vector2.zero);
        Visual(r, "DriftShoryuken", "DriftShoryuken__animatedSprite", "default");
        var shoryuken = Done(r, "DriftShoryuken");

        r = Make("DriftDiamondCharged", typeof(X8DriftDiamondCharged), false);
        Box(r.GetComponent<BoxCollider2D>(), new Vector2(28, 32), Vector2.zero);
        Visual(r, "DriftDiamondCharged", "DriftDiamondCharged__animatedSprite", "default");
        r.GetComponent<X8DriftDiamondCharged>().crash = Audio(r, "crash", "Ice Break");
        Done(r, "DriftDiamondCharged");

        var ice = new GameObject("IcePlatform");
        var iceAn = Visual(ice, "IcePlatform", "IcePlatform__animatedSprite", "idle");
        var iceSolid = Child(ice, "collision"); var ib = iceSolid.AddComponent<BoxCollider2D>(); ib.size = new Vector2(32, 12) * P; ib.offset = new Vector2(0, -1f) * P;
        var ic = ice.AddComponent<X8IcePlatform>();
        ic.solid = ib; ic.visual = ice.GetComponent<SpriteRenderer>(); ic.anim = iceAn;
        ic.icebreak = Audio(ice, "icebreak", "Ice Break");
        Done(ice, "IcePlatform");

        // ================================================================ Crystal Bouncer
        r = Make("CrystalBouncer", typeof(X8CrystalBouncer), false);
        Box(r.GetComponent<BoxCollider2D>(), new Vector2(16, 16), new Vector2(0, -1));
        Visual(r, "CrystalBouncer", "CrystalBouncer__animatedSprite", "default");
        var cb = r.GetComponent<X8CrystalBouncer>(); cb.popInTime = 0.016f;
        cb.bounceSound = Audio(r, "sound", "BlastLaunch - Bounce");
        var bouncer = Done(r, "CrystalBouncer");

        r = Make("CrystalWall", typeof(X8CrystalWall), false);
        Box(r.GetComponent<BoxCollider2D>(), new Vector2(25, 70), new Vector2(0, -32));          // dano
        var cwAn = Visual(r, "CrystalWall", "crystalwall", "start");
        var plat = Child(r, "platform"); var pb = plat.AddComponent<BoxCollider2D>(); pb.size = new Vector2(22, 59) * P; pb.offset = new Vector2(0, 27.5f) * P;
        var cw = r.GetComponent<X8CrystalWall>();
        cw.platform = pb; cw.animator = cwAn;
        cw.appearSound = Audio(r, "appear", "Trilobyte - Create Crystal");
        cw.breakSound = Audio(r, "break", "Ice Break");
        var wall = Done(r, "CrystalWall");

        r = Make("CrystalWallStarter", typeof(X8CrystalWallStarter), false);
        Box(r.GetComponent<BoxCollider2D>(), new Vector2(32, 8), Vector2.zero);
        Visual(r, "CrystalWallStarter", "CrystalWallStarterProjectile__animatedSprite", "default");
        r.GetComponent<X8CrystalWallStarter>().wall = wall.GetComponent<X8CrystalWall>();
        var starter = Done(r, "CrystalWallStarter");

        // ================================================================ Optic Shield
        r = Make("OpticLaser", typeof(X8OpticLaser), false, false);
        Box(r.GetComponent<BoxCollider2D>(), new Vector2(901, 24), new Vector2(469.5f, 0));
        var line = Child(r, "animatedSprite"); LocalPx(line, 24, 0); line.transform.localScale = new Vector3(14, 1, 1);
        Visual(line, "OpticLaser_line", "optic_shield", "line");
        var shock = Child(r, "shockwave"); LocalPx(shock, 27, 0);
        var ol = r.GetComponent<X8OpticLaser>();
        ol.shockwave = Visual(shock, "OpticLaser_shockwave", "optic_shield", "shot", 7);
        ol.sprite = line.transform;
        var opticLaser = Done(r, "OpticLaser");

        r = Make("OpticShield", typeof(X8OpticShieldBubble), true);
        Circle(r.GetComponent<CircleCollider2D>(), 40f, Vector2.zero);
        Visual(r, "OpticShield_front", "optic_shield", "idle", 7);
        var bubble = r.GetComponent<X8OpticShieldBubble>();
        bubble.front = r.GetComponent<SpriteRenderer>();
        var back = Child(r, "back_shield");
        bubble.backAnimator = Visual(back, "OpticShield_back", "optic_shield", "idle", 5);
        bubble.back = back.GetComponent<SpriteRenderer>();
        bubble.laser = opticLaser.GetComponent<X8OpticLaser>();
        bubble.shotSound = Audio(r, "shot_sound", "FX - GenesisLaser");
        var shield = Done(r, "OpticShield");

        r = Make("OpticShieldCharged", typeof(X8OpticShieldCharged), false);
        Box(r.GetComponent<BoxCollider2D>(), new Vector2(90, 423), new Vector2(0, -211.5f));
        var oc = r.GetComponent<X8OpticShieldCharged>();
        oc.animator = Visual(r, "OpticShieldCharged", "optic_laser", "start");
        oc.animator2 = Visual(Child(r, "animatedSprite2"), "OpticShieldCharged_mid", "optic_laser_mid", "start", 7);
        oc.thunder = Audio(r, "thunder", "OpticShield - Laser Hit");
        var opticC = Done(r, "OpticShieldCharged");

        // ================================================================ Fire Dash
        r = Make("FireDash", typeof(X8FireDashProjectile), false);
        Box(r.GetComponent<BoxCollider2D>(), new Vector2(42, 46), new Vector2(21, 0));
        Visual(r, "FireDash", "FireDash__animatedSprite", "default");
        var fd = Done(r, "FireDash");

        r = Make("FireDashCharged", typeof(X8FireDashCharged), true);
        Circle(r.GetComponent<CircleCollider2D>(), 46f, Vector2.zero);
        Visual(r, "FireDashCharged", "FireDashCharged__animatedSprite", "default");
        r.GetComponent<X8FireDashCharged>().wallHit = Audio(r, "wallhit", "Rooster - Wallhit");
        var fdc = Done(r, "FireDashCharged");

        // ================================================================ Giga Crash (XDrive não tem prefab de tiro)
        r = Make("GigaCrashExplosion", typeof(X8GigaCrashExplosion), false);
        Box(r.GetComponent<BoxCollider2D>(), new Vector2(398, 224), Vector2.zero);
        Visual(r, "GigaCrashExplosion", "big_explosion", "intro", 8, Fx);
        var gx = r.GetComponent<X8GigaCrashExplosion>();
        var blackGo = Child(r, "black"); var gb = blackGo.AddComponent<SpriteRenderer>();
        gb.sprite = SpriteOf("title_bg"); gb.color = Color.black; gb.sortingOrder = -1000;
        if (gb.sprite) { var sz = gb.sprite.bounds.size; blackGo.transform.localScale = new Vector3(Mathf.Max(1f, 400f * P / sz.x), Mathf.Max(1f, 226f * P / sz.y), 1f); }
        var redGo = Child(r, "red_bg");
        Visual(redGo, "GigaCrashExplosion_red_bg", "boss_intro_bg", "default", 10, Fx);
        gx.red = redGo.GetComponent<SpriteRenderer>();
        gx.black = gb;
        gx.sound = Audio(r, "sound", "FX - Giga Crash Shot");
        var crashExpl = Done(r, "GigaCrashExplosion");

        r = Make("GigaCrashStart", typeof(X8GigaCrashStart), false);
        Box(r.GetComponent<BoxCollider2D>(), new Vector2(4, 4), Vector2.zero);
        var gs = r.GetComponent<X8GigaCrashStart>();
        gs.animator = Visual(r, "GigaCrashStart", "gigacrash", "intro");
        var flash = Child(r, "flash");
        gs.flashAnimator = Visual(flash, "GigaCrashStart_flash", "CrashIllusion__flash", "default", 9);
        gs.flash = flash.transform;
        gs.crash = crashExpl.GetComponent<X8GigaCrashExplosion>();
        Audio(r, "sound", "FX - Giga Crash Start 2");
        var crashStart = Done(r, "GigaCrashStart");

        // ================================================================ liga os prefabs nos X8WeaponData (e ícones, sons, etc.)
        AssetDatabase.SaveAssets();
        X8WeaponAssetBuilder.Run();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Note("GigaCrashStart toca 'sound' (FX - Giga Crash Start 2) só se o X8GigaCrashWeapon/Start chamar; o AudioSource já está no prefab.");
        Note("Partículas (ParticleSystem: trail, remains, smoke...) continuam opcionais e vazias: os scripts checam null.");
        EndReport("prefabs das armas dos chefes");
    }

    // ------------------------------------------------------------------ helpers
    /// <summary>Filho com X8TargetTracker + Rigidbody2D cinemático próprio: assim o gatilho do tracker NÃO dispara o OnTriggerEnter2D do projétil (dano) no objeto raiz.</summary>
    static GameObject Tracker(GameObject parent, string name)
    {
        var g = Child(parent, name);
        var rb = g.AddComponent<Rigidbody2D>(); rb.bodyType = RigidbodyType2D.Kinematic; rb.gravityScale = 0;
        g.AddComponent<X8TargetTracker>();
        return g;
    }

    static GameObject Done(GameObject root, string name)
    {
        ApplyMasks(root);
        return Save(root, Dir, name);
    }
}
#endif
