#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

/// <summary>
/// Tools > X8 > Criar armas dos chefes: gera os 10 X8WeaponData com os valores extraídos dos .tres do Godot
/// (cooldown, custos, cores). Ícones, sons e prefabs de projétil você arrasta depois (ou o builder tenta achar por nome).
/// </summary>
public static class X8WeaponAssetBuilder
{
    struct W { public string file, name, collectible; public float cd, reg, chg; public string icon, snd, csnd; public float[] c; }

    static readonly W[] Weapons =
    {
        new W{file="OpticShield", name="OpticShield", collectible="sunflower_weapon", cd=0.15f, reg=2f, chg=5f, icon="selectable_weapon_01", snd="FX - Silence", csnd="FX - Silence",
              c=new[]{0.9882f,0.8824f,0.4471f, 0.9098f,0.6588f,0.1882f, 0.6588f,0.4078f,0.1255f, 0.9882f,0.9882f,0.9098f, 0.5922f,0.7451f,0.5922f, 0.3647f,0.4745f,0.3843f}},
        new W{file="SqueezeBomb", name="SqueezeBomb", collectible="antonion_weapon", cd=1f, reg=1f, chg=4f, icon="selectable_weapon_02", snd="Mantis - DarkArrow", csnd="swipe",
              c=new[]{0.8353f,0.5725f,0.9451f, 0.6118f,0.3255f,0.8039f, 0.2667f,0.2275f,0.5098f, 0.9961f,0.7451f,0.7647f, 0.9255f,0.4392f,0.5216f, 0.5333f,0.2667f,0.3333f}},
        new W{file="DarkArrow", name="DarkArrow", collectible="mantis_weapon", cd=0.1f, reg=0.333f, chg=3f, icon="selectable_weapon_03", snd="Mantis - DarkArrow", csnd="swipe",
              c=new[]{0.4431f,0.4431f,0.4431f, 0.2392f,0.2549f,0.3608f, 0.1843f,0.1804f,0.2824f, 0.7137f,0.5569f,0.7804f, 0.4863f,0.3647f,0.5647f, 0.2353f,0.1961f,0.2863f}},
        new W{file="ThunderDancer", name="ThunderDancer", collectible="manowar_weapon", cd=0.05f, reg=0.5f, chg=8f, icon="selectable_weapon_04", snd="FX - Electric Spark", csnd="Rooster - Highkick",
              c=new[]{0.3333f,0.8471f,0.7373f, 0.2078f,0.6196f,0.6f, 0.2118f,0.3176f,0.4157f, 0.9882f,0.8824f,0.4471f, 0.7294f,0.6941f,0.2118f, 0.4f,0.5098f,0.2078f}},
        new W{file="BlastLauncher", name="BlastLauncher", collectible="panda_weapon", cd=0.65f, reg=3f, chg=4f, icon="selectable_weapon_05", snd="BlastLaunch - Fire", csnd="60 - MMX - Enemy Missile Fire",
              c=new[]{0.3843f,0.8471f,0.3843f, 0.2431f,0.6196f,0.3098f, 0.2118f,0.3686f,0.3569f, 0.8824f,0.9176f,0.6627f, 0.5686f,0.6588f,0.3216f, 0.3176f,0.4392f,0.2667f}},
        new W{file="CrystalBouncer", name="CrystalBouncer", collectible="trilobyte_weapon", cd=0.3f, reg=0.4f, chg=4f, icon="selectable_weapon_06", snd="60 - MMX - Enemy Missile Fire", csnd="CrystalWall - shot",
              c=new[]{0.8627f,0.6471f,0.4549f, 0.7098f,0.4196f,0.1294f, 0.4314f,0.2314f,0.1294f, 0.9608f,0.9333f,0.8196f, 0.8706f,0.7333f,0.4745f, 0.6196f,0.4824f,0.3294f}},
        new W{file="DriftDiamond", name="DriftDiamond", collectible="yeti_weapon", cd=0.3f, reg=1f, chg=4f, icon="selectable_weapon_07", snd="Yeti - Throw", csnd="JUMP",
              c=new[]{0.9412f,0.9412f,0.9412f, 0.5922f,0.6588f,0.749f, 0.3373f,0.3922f,0.5412f, 0.6941f,0.8627f,0.8863f, 0.4902f,0.6902f,0.8902f, 0.2314f,0.2784f,0.5059f}},
        new W{file="FireDash", name="FireDash", collectible="rooster_weapon", cd=0.65f, reg=2.8f, chg=4f, icon="selectable_weapon_08", snd="Rooster - Lowkick2", csnd="Rooster - Highkick",
              c=new[]{0.949f,0.3765f,0.1804f, 0.7804f,0.2431f,0.149f, 0.498f,0.102f,0.2588f, 1f,0.9216f,0.6039f, 0.9098f,0.6588f,0.1882f, 0.6588f,0.4078f,0.1255f}},
        new W{file="GigaCrash", name="GigaCrash", collectible="full_icarus", cd=0.1f, reg=1f, chg=4f, icon="selectable_weapon_10", snd="", csnd="",
              c=new[]{0.9725f,0.7529f,0f, 1f,0.2157f,0.2157f, 0.8902f,0f,0.1686f, 0.4706f,0.9412f,0.9176f, 0.2392f,0.698f,0.7569f, 0.0784f,0.4392f,0.4902f}},
        new W{file="XDrive", name="XDrive", collectible="full_hermes", cd=0.1f, reg=1f, chg=4f, icon="selectable_weapon_09", snd="", csnd="",
              c=new[]{0.4706f,0.8471f,0.9412f, 0f,0.502f,0.9725f, 0.0941f,0.3451f,0.6902f, 0.4706f,0.8471f,0.9412f, 0.3137f,0.6275f,0.9412f, 0.0941f,0.3451f,0.6902f}},
    };

    [MenuItem("Tools/X8/Criar armas dos chefes")]
    public static void Build()
    {
        const string dir = "Assets/X8/Data/Weapons";
        if (!AssetDatabase.IsValidFolder(dir)) AssetDatabase.CreateFolder("Assets", "X8Weapons");

        foreach (var w in Weapons)
        {
            string path = dir + "/" + w.file + ".asset";
            var d = AssetDatabase.LoadAssetAtPath<X8WeaponData>(path);
            if (d == null) { d = ScriptableObject.CreateInstance<X8WeaponData>(); AssetDatabase.CreateAsset(d, path); }

            d.weaponName = w.name; d.collectible = w.collectible;
            d.cooldown = w.cd; d.regularAmmoCost = w.reg; d.chargedAmmoCost = w.chg;
            d.colors = new Color[6];
            for (int i = 0; i < 6; i++) d.colors[i] = new Color(w.c[i * 3], w.c[i * 3 + 1], w.c[i * 3 + 2], 1f);

            if (d.iconTexture == null) d.iconTexture = FindTexture(w.icon);
            if (d.sound == null) d.sound = FindClip(w.snd);
            if (d.chargedSound == null) d.chargedSound = FindClip(w.csnd);
            EditorUtility.SetDirty(d);
        }
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("X8: 10 armas criadas em " + dir + ". Arraste os prefabs de projétil (regularShot/chargedShot) em cada uma.");
    }

    static Texture2D FindTexture(string name)
    {
        foreach (var g in AssetDatabase.FindAssets(name + " t:Texture2D"))
        {
            string p = AssetDatabase.GUIDToAssetPath(g);
            if (System.IO.Path.GetFileNameWithoutExtension(p) == name) return AssetDatabase.LoadAssetAtPath<Texture2D>(p);
        }
        return null;
    }

    static AudioClip FindClip(string name)
    {
        if (string.IsNullOrEmpty(name)) return null;
        foreach (var g in AssetDatabase.FindAssets(name + " t:AudioClip"))
        {
            string p = AssetDatabase.GUIDToAssetPath(g);
            if (System.IO.Path.GetFileNameWithoutExtension(p) == name) return AssetDatabase.LoadAssetAtPath<AudioClip>(p);
        }
        return null;
    }
}
#endif
