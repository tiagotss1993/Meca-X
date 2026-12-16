#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

/// <summary>Tools > X8 > Criar Sub Tanks: gera os 4 X8SubtankData (capacidade 24) em Assets/X8/Data/Subtanks.</summary>
public static class X8SubtankAssetBuilder
{
    [MenuItem("Tools/X8/Criar Sub Tanks")]
    public static void Build()
    {
        const string dir = "Assets/X8/Data/Subtanks";
        if (!AssetDatabase.IsValidFolder(dir)) AssetDatabase.CreateFolder("Assets", "X8Subtanks");
        foreach (var id in X8Subtanks.AllIds)
        {
            string path = dir + "/" + id + ".asset";
            var d = AssetDatabase.LoadAssetAtPath<X8SubtankData>(path);
            if (d == null) { d = ScriptableObject.CreateInstance<X8SubtankData>(); AssetDatabase.CreateAsset(d, path); }
            d.id = id; d.capacity = 24;
            EditorUtility.SetDirty(d);
        }
        AssetDatabase.SaveAssets();
        Debug.Log("X8: 4 Sub Tanks criados em " + dir + ". Arraste-os na lista 'tanks' do X8SubtankManager (ordem: sunflower, rooster, trilobyte, yeti).");
    }
}
#endif
