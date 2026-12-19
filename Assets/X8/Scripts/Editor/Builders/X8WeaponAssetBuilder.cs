#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEngine;
using static X8BuildKit;

/// <summary>
/// Tools > X8 > Criar armas dos chefes: cria/atualiza os 10 X8WeaponData em Assets/X8/Data/Weapons com os valores do Godot
/// (cooldown, custos, cores) e PREENCHE sozinho, procurando pelo nome no projeto:
///   iconTexture (selectable_weapon_NN), icon (sprite 10x10 recortado do iconTexture), fadedIconTexture (faded_weapon_NN),
///   sound / chargedSound (AudioClips) e regularShot / chargedShot (prefabs de Prefabs/Weapons/Boss).
/// Os prefabs de tiro são ligados de novo toda vez (os do Boss builder chamam Run() no final).
/// Seus ajustes manuais em campos de referência já preenchidos de icon/sons são preservados; os prefabs são sempre religados.
/// </summary>
public static class X8WeaponAssetBuilder
{
    struct W { public string file, name, collectible; public float cd, reg, chg; public string icon, snd, csnd; public float[] c; public string shot, charged; }

    static readonly W[] Weapons =
    {
        new W{file="OpticShield", shot="OpticShield", charged="OpticShieldCharged", name="OpticShield", collectible="sunflower_weapon", cd=0.15f, reg=2f, chg=5f, icon="selectable_weapon_01", snd="FX - Silence", csnd="FX - Silence",
              c=new[]{0.9882f,0.8824f,0.4471f, 0.9098f,0.6588f,0.1882f, 0.6588f,0.4078f,0.1255f, 0.9882f,0.9882f,0.9098f, 0.5922f,0.7451f,0.5922f, 0.3647f,0.4745f,0.3843f}},
        new W{file="SqueezeBomb", shot="SqueezeBomb", charged="", name="SqueezeBomb", collectible="antonion_weapon", cd=1f, reg=1f, chg=4f, icon="selectable_weapon_02", snd="Mantis - DarkArrow", csnd="swipe",
              c=new[]{0.8353f,0.5725f,0.9451f, 0.6118f,0.3255f,0.8039f, 0.2667f,0.2275f,0.5098f, 0.9961f,0.7451f,0.7647f, 0.9255f,0.4392f,0.5216f, 0.5333f,0.2667f,0.3333f}},
        new W{file="DarkArrow", shot="DarkArrow", charged="DarkArrowCharged", name="DarkArrow", collectible="mantis_weapon", cd=0.1f, reg=0.333f, chg=3f, icon="selectable_weapon_03", snd="Mantis - DarkArrow", csnd="swipe",
              c=new[]{0.4431f,0.4431f,0.4431f, 0.2392f,0.2549f,0.3608f, 0.1843f,0.1804f,0.2824f, 0.7137f,0.5569f,0.7804f, 0.4863f,0.3647f,0.5647f, 0.2353f,0.1961f,0.2863f}},
        new W{file="ThunderDancer", shot="ThunderDancer", charged="ThunderDancerEnd", name="ThunderDancer", collectible="manowar_weapon", cd=0.05f, reg=0.5f, chg=8f, icon="selectable_weapon_04", snd="FX - Electric Spark", csnd="Rooster - Highkick",
              c=new[]{0.3333f,0.8471f,0.7373f, 0.2078f,0.6196f,0.6f, 0.2118f,0.3176f,0.4157f, 0.9882f,0.8824f,0.4471f, 0.7294f,0.6941f,0.2118f, 0.4f,0.5098f,0.2078f}},
        new W{file="BlastLauncher", shot="BlastLaunch", charged="BlastLaunchCharged", name="BlastLauncher", collectible="panda_weapon", cd=0.65f, reg=3f, chg=4f, icon="selectable_weapon_05", snd="BlastLaunch - Fire", csnd="60 - MMX - Enemy Missile Fire",
              c=new[]{0.3843f,0.8471f,0.3843f, 0.2431f,0.6196f,0.3098f, 0.2118f,0.3686f,0.3569f, 0.8824f,0.9176f,0.6627f, 0.5686f,0.6588f,0.3216f, 0.3176f,0.4392f,0.2667f}},
        new W{file="CrystalBouncer", shot="CrystalBouncer", charged="CrystalWallStarter", name="CrystalBouncer", collectible="trilobyte_weapon", cd=0.3f, reg=0.4f, chg=4f, icon="selectable_weapon_06", snd="60 - MMX - Enemy Missile Fire", csnd="CrystalWall - shot",
              c=new[]{0.8627f,0.6471f,0.4549f, 0.7098f,0.4196f,0.1294f, 0.4314f,0.2314f,0.1294f, 0.9608f,0.9333f,0.8196f, 0.8706f,0.7333f,0.4745f, 0.6196f,0.4824f,0.3294f}},
        new W{file="DriftDiamond", shot="DriftDiamond", charged="DriftShoryuken", name="DriftDiamond", collectible="yeti_weapon", cd=0.3f, reg=1f, chg=4f, icon="selectable_weapon_07", snd="Yeti - Throw", csnd="JUMP",
              c=new[]{0.9412f,0.9412f,0.9412f, 0.5922f,0.6588f,0.749f, 0.3373f,0.3922f,0.5412f, 0.6941f,0.8627f,0.8863f, 0.4902f,0.6902f,0.8902f, 0.2314f,0.2784f,0.5059f}},
        new W{file="FireDash", shot="FireDash", charged="FireDashCharged", name="FireDash", collectible="rooster_weapon", cd=0.65f, reg=2.8f, chg=4f, icon="selectable_weapon_08", snd="Rooster - Lowkick2", csnd="Rooster - Highkick",
              c=new[]{0.949f,0.3765f,0.1804f, 0.7804f,0.2431f,0.149f, 0.498f,0.102f,0.2588f, 1f,0.9216f,0.6039f, 0.9098f,0.6588f,0.1882f, 0.6588f,0.4078f,0.1255f}},
        new W{file="GigaCrash", shot="GigaCrashStart", charged="", name="GigaCrash", collectible="full_icarus", cd=0.1f, reg=1f, chg=4f, icon="selectable_weapon_10", snd="", csnd="",
              c=new[]{0.9725f,0.7529f,0f, 1f,0.2157f,0.2157f, 0.8902f,0f,0.1686f, 0.4706f,0.9412f,0.9176f, 0.2392f,0.698f,0.7569f, 0.0784f,0.4392f,0.4902f}},
        new W{file="XDrive", shot="", charged="", name="XDrive", collectible="full_hermes", cd=0.1f, reg=1f, chg=4f, icon="selectable_weapon_09", snd="", csnd="",
              c=new[]{0.4706f,0.8471f,0.9412f, 0f,0.502f,0.9725f, 0.0941f,0.3451f,0.6902f, 0.4706f,0.8471f,0.9412f, 0.3137f,0.6275f,0.9412f, 0.0941f,0.3451f,0.6902f}},
    };

    const string DataDir = "Assets/X8/Data/Weapons";

    [MenuItem("Tools/X8/Criar armas dos chefes")]
    public static void Build()
    {
        BeginReport();
        Run();
        EndReport("armas dos chefes (X8WeaponData)");
    }

    /// <summary>Faz o trabalho sem abrir/fechar relatório (usado também pelo X8BossWeaponPrefabBuilder).</summary>
    public static void Run()
    {
        EnsureFolder(DataDir);
        foreach (var w in Weapons)
        {
            string path = DataDir + "/" + w.file + ".asset";
            var d = AssetDatabase.LoadAssetAtPath<X8WeaponData>(path);
            if (d == null) { d = ScriptableObject.CreateInstance<X8WeaponData>(); AssetDatabase.CreateAsset(d, path); }

            d.weaponName = w.name; d.collectible = w.collectible;
            d.cooldown = w.cd; d.regularAmmoCost = w.reg; d.chargedAmmoCost = w.chg;
            d.colors = new Color[6];
            for (int i = 0; i < 6; i++) d.colors[i] = new Color(w.c[i * 3], w.c[i * 3 + 1], w.c[i * 3 + 2], 1f);

            // ---- ícones
            if (d.iconTexture == null) d.iconTexture = Tex(w.icon, true, "/WeaponIcons/");
            if (d.fadedIconTexture == null) d.fadedIconTexture = Tex(w.icon.Replace("selectable_weapon_", "faded_weapon_"), true, "/WeaponIcons/");
            if (d.icon == null && d.iconTexture != null) d.icon = HudSprite(d.iconTexture);

            // ---- sons
            if (d.sound == null) d.sound = Clip(w.snd);
            if (d.chargedSound == null) d.chargedSound = Clip(w.csnd);

            // ---- prefabs de tiro (sempre religados)
            var reg = ShotPrefab(w.shot); var chg = ShotPrefab(w.charged);
            if (reg != null) d.regularShot = reg;
            else if (!string.IsNullOrEmpty(w.shot)) Miss("prefab '" + w.shot + "' (regularShot de " + w.name + ") - rode Criar prefabs das armas dos chefes");
            if (chg != null) d.chargedShot = chg;
            else if (!string.IsNullOrEmpty(w.charged)) Miss("prefab '" + w.charged + "' (chargedShot de " + w.name + ") - rode Criar prefabs das armas dos chefes");
            EditorUtility.SetDirty(d);
        }
        AssetDatabase.SaveAssets();
    }

    static Projectile ShotPrefab(string name)
    {
        if (string.IsNullOrEmpty(name)) return null;
        var go = AssetDatabase.LoadAssetAtPath<GameObject>(X8BossWeaponPrefabBuilder.Dir + "/" + name + ".prefab");
        return go ? go.GetComponent<Projectile>() : null;
    }

    /// <summary>
    /// Sprite 10x10 do HUD = mesmo recorte do X8Hud.CropWeaponIcon (retângulo 3,3 de 10x10 numa imagem 16x16, PPU 1).
    /// Vira um sprite "fatiado" dentro do próprio selectable_weapon_NN.png (o PNG continua sendo uma Texture2D normal).
    /// </summary>
    static Sprite HudSprite(Texture2D tex)
    {
        string path = AssetDatabase.GetAssetPath(tex);
        var imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (imp == null) return null;
        string spriteName = tex.name + "_hud";
        bool has = imp.textureType == TextureImporterType.Sprite && imp.spriteImportMode == SpriteImportMode.Multiple
                   && imp.spritesheet.Any(sm => sm.name == spriteName);
        if (!has)
        {
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Multiple;
            imp.spritePixelsPerUnit = 1;
            imp.filterMode = FilterMode.Point;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            var meta = new SpriteMetaData { name = spriteName, rect = new Rect(3, tex.height - 3 - 10, 10, 10), alignment = (int)SpriteAlignment.Center, pivot = new Vector2(0.5f, 0.5f) };
            imp.spritesheet = new[] { meta };
            imp.SaveAndReimport();
        }
        foreach (var o in AssetDatabase.LoadAllAssetsAtPath(path)) if (o is Sprite s && s.name == spriteName) return s;
        return null;
    }
}
#endif
