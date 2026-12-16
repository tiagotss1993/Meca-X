#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>Tools > X8 > Criar conquistas: cria os 66 X8Achievement (nome = id do Godot) e o X8AchievementOrder na ordem original.
/// Ícones: procura um Sprite com o nome do ícone em Assets/X8/Art/UI/Achievements (opcional).</summary>
public static class X8AchievementAssetBuilder
{
    struct Row { public string id, location, icon; public bool disabled; public Row(string i, string l, bool d, string ic) { id = i; location = l; disabled = d; icon = ic; } }

    static readonly Row[] Rows =
    {
        new Row("BEATINTRO", "", false, "achievicon_default"),
        new Row("DEFEATEDANY", "", true, "achievicon_default"),
        new Row("SUNFLOWERGOTSSSRANK", "", false, "achievicon_default"),
        new Row("SUNFLOWERBUSTERONLY", "", false, "achievicon_default"),
        new Row("SUNFLOWERNAKED", "", false, "achievicon_default"),
        new Row("SUNFLOWERNODAMAGE", "", false, "achievicon_default"),
        new Row("ANTONIONNOROTATION", "", false, "achievicon_default"),
        new Row("ANTONIONBUSTERONLY", "antonion achievement handler", false, "achievicon_default"),
        new Row("ANTONIONNAKED", "antonion achievement handler", false, "achievicon_default"),
        new Row("ANTONIONNODAMAGE", "antonion achievement handler", false, "achievicon_default"),
        new Row("MANTISUNDETECTED", "", false, "achievicon_default"),
        new Row("MANTISLIT", "", false, "achievicon_default"),
        new Row("MANTISBUSTERONLY", "", false, "achievicon_default"),
        new Row("MANTISNAKED", "", false, "achievicon_default"),
        new Row("MANTISNODAMAGE", "", false, "achievicon_default"),
        new Row("MANOWARDOOREXPLODED", "", false, "achievicon_default"),
        new Row("MANOWARBUSTERONLY", "", false, "achievicon_default"),
        new Row("MANOWARNAKED", "", false, "achievicon_default"),
        new Row("MANOWARNODAMAGE", "", false, "achievicon_default"),
        new Row("PANDARIDEREACHED", "", false, "achievicon_default"),
        new Row("PANDABUSTERONLY", "", false, "achievicon_default"),
        new Row("PANDANAKED", "", false, "achievicon_default"),
        new Row("PANDANODAMAGE", "", false, "achievicon_default"),
        new Row("SURFEDONMISSILE", "", false, "achievicon_default"),
        new Row("TRILOBYTEBUSTERONLY", "", false, "achievicon_default"),
        new Row("TRILOBYTENAKED", "", false, "achievicon_default"),
        new Row("TRILOBYTENODAMAGE", "", false, "achievicon_default"),
        new Row("PELEDOSGAMES", "", false, "achievicon_default"),
        new Row("YETIDOOREXPLODED", "", false, "achievicon_default"),
        new Row("YETIBUSTERONLY", "", false, "achievicon_default"),
        new Row("YETINAKED", "", false, "achievicon_default"),
        new Row("YETINODAMAGE", "", false, "achievicon_default"),
        new Row("ROOSTERFROZEN", "", false, "achievicon_default"),
        new Row("ROOSTERBUSTERONLY", "", false, "achievicon_default"),
        new Row("ROOSTERNAKED", "", false, "achievicon_default"),
        new Row("ROOSTERNODAMAGE", "", false, "achievicon_default"),
        new Row("VILEDEFEATEDTWICE", "", false, "achievicon_default"),
        new Row("DEFEATEDALL", "on_stage_select", false, "achievicon_default"),
        new Row("COLLECTALLHEARTS", "", false, "achievicon_default"),
        new Row("COLLECTALLSUBTANKS", "", false, "achievicon_default"),
        new Row("COLLECTFULLHERMES", "", false, "achievicon_default"),
        new Row("COLLECTFULLICARUS", "", false, "achievicon_default"),
        new Row("XDRIVEDODGE", "", false, "achievicon_default"),
        new Row("GIGACRUSHKILL", "", false, "achievicon_default"),
        new Row("PERFECTKILL", "", false, "achievicon_default"),
        new Row("VILEJAKOBDEFEATED", "", false, "achievicon_default"),
        new Row("VILEJAKOBBUSTERONLY", "", false, "achievicon_default"),
        new Row("VILEJAKOBNAKED", "", false, "achievicon_default"),
        new Row("VILEJAKOBNODAMAGE", "", false, "achievicon_default"),
        new Row("GATEWAYFIESTA", "", false, "achievicon_default"),
        new Row("COPYDEFEATED", "", false, "achievicon_default"),
        new Row("COPYBUSTERONLY", "", false, "achievicon_default"),
        new Row("COPYNAKED", "", false, "achievicon_default"),
        new Row("COPYNODAMAGE", "", false, "achievicon_default"),
        new Row("VILESIGMADEFEATED", "", false, "achievicon_default"),
        new Row("VILEDEVILBEARDEFEATED", "", false, "achievicon_default"),
        new Row("SIGMANAKED", "", false, "achievicon_default"),
        new Row("SIGMANODAMAGE", "", false, "achievicon_default"),
        new Row("LUMINENAKED", "", false, "achievicon_default"),
        new Row("LUMINENODAMAGE", "", false, "achievicon_default"),
        new Row("SERAPHNAKED", "", false, "achievicon_default"),
        new Row("SERAPHNODAMAGE", "", false, "achievicon_default"),
        new Row("SERAPHDEFEATED", "", false, "achievicon_default"),
        new Row("SECRET1DEFEATED", "", false, "achievicon_default"),
        new Row("SECRET2DEFEATED", "", false, "achievicon_default"),
        new Row("SECRET3DEFEATED", "", false, "achievicon_default"),
    };

    [MenuItem("Tools/X8/Criar conquistas")]
    public static void Build()
    {
        const string dir = "Assets/X8/Data/Achievements";
        const string res = "Assets/X8/Resources";
        Directory.CreateDirectory(dir); Directory.CreateDirectory(res);
        var list = new X8Achievement[Rows.Length];
        for (int i = 0; i < Rows.Length; i++)
        {
            var r = Rows[i];
            string path = $"{dir}/{r.id}.asset";
            var a = AssetDatabase.LoadAssetAtPath<X8Achievement>(path);
            if (!a) { a = ScriptableObject.CreateInstance<X8Achievement>(); AssetDatabase.CreateAsset(a, path); }
            a.location = r.location; a.disabled = r.disabled;
            if (!a.icon)
            {
                var guids = AssetDatabase.FindAssets(r.icon + " t:Sprite", new[] { "Assets/X8/Art/UI/Achievements" });
                if (guids.Length > 0) a.icon = AssetDatabase.LoadAssetAtPath<Sprite>(AssetDatabase.GUIDToAssetPath(guids[0]));
            }
            EditorUtility.SetDirty(a);
            list[i] = a;
        }
        string op = res + "/X8AchievementOrder.asset";
        var order = AssetDatabase.LoadAssetAtPath<X8AchievementOrder>(op);
        if (!order) { order = ScriptableObject.CreateInstance<X8AchievementOrder>(); AssetDatabase.CreateAsset(order, op); }
        order.order = list; EditorUtility.SetDirty(order);
        AssetDatabase.SaveAssets();
        Debug.Log("X8: " + list.Length + " conquistas criadas em " + dir);
    }
}
#endif
