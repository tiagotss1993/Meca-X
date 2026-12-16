#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

/// <summary>
/// Cria os 3 prefabs de tiro do X e os efeitos de impacto:
///   nível 0  Lemon          (lemon.json)        dano 1,  velocidade 360 px/s
///   nível 1  Medium Buster  (medium_shot.json)  dano 5,  velocidade 360 px/s
///   nível 2  Charged Buster (heavy_shot.json)   dano 10, velocidade 420 px/s
/// (nível 3 / super usa o mesmo prefab pesado, como no original.)
/// Antes: importe lemon.json, medium_shot.json e heavy_shot.json com o AsepriteJsonImporter e coloque
/// lemon_hit.png e charge_hit.png (pasta Effects) no projeto.
/// Se um objeto com PlayerController2D estiver selecionado na cena, os prefabs são atribuídos a ele.
/// </summary>
public static class X8BusterPrefabBuilder
{
    const string OutDir = "Assets/X8/Prefabs/Weapons";

    [MenuItem("Tools/X8/Create Buster Prefabs")]
    static void Build()
    {
        float ppu = EditorPrefs.GetInt("X8Ase.ppu", 16);
        if (!AssetDatabase.IsValidFolder(OutDir)) AssetDatabase.CreateFolder("Assets", "X8Prefabs");

        var hitBasic = MakeHit("HitBasic", "lemon_hit", ppu);
        var hitBig = MakeHit("HitBig", "charge_hit", ppu);

        var lemon  = MakeShot("Lemon", "lemon", new Vector2(30, 22), new Vector2(1, 0), 360f, 1f, hitBasic, ppu);
        var medium = MakeShot("MediumBuster", "medium_shot", new Vector2(30, 32), Vector2.zero, 360f, 5f, hitBasic, ppu);
        var heavy  = MakeShot("ChargedBuster", "heavy_shot", new Vector2(34, 36), Vector2.zero, 420f, 10f, hitBig, ppu);

        if (lemon == null || medium == null || heavy == null)
        {
            Debug.LogError("X8: não achei os controllers lemon / medium_shot / heavy_shot. Importe os JSON antes.");
            return;
        }

        var player = Selection.activeGameObject ? Selection.activeGameObject.GetComponent<PlayerController2D>() : null;
        if (player != null)
        {
            Undo.RecordObject(player, "Atribuir tiros");
            player.shotPrefabs = new[] { lemon, medium, heavy };
            EditorUtility.SetDirty(player);
            Debug.Log("X8: prefabs atribuídos em PlayerController2D.shotPrefabs.");
        }
        else Debug.Log("X8: prefabs criados em Assets/X8/Prefabs/Weapons. Arraste [Lemon, MediumBuster, ChargedBuster] em Shot Prefabs do PlayerController2D.");
        AssetDatabase.SaveAssets();
    }

    static GameObject MakeHit(string name, string textureName, float ppu)
    {
        var tex = FindAsset<Texture2D>(textureName);
        if (tex == null) { Debug.LogWarning($"X8: textura '{textureName}' não encontrada; sem efeito de impacto."); return null; }
        var go = new GameObject(name);
        var sr = go.AddComponent<SpriteRenderer>(); sr.sortingOrder = 60;
        var a = go.AddComponent<GridSpriteAnimator>();
        a.texture = tex; a.hframes = 2; a.vframes = 2; a.fps = 32f; a.loop = false; a.destroyOnEnd = true;
        a.pixelsPerUnit = ppu; a.flipYChance = 0.5f;
        var prefab = PrefabUtility.SaveAsPrefabAsset(go, $"{OutDir}/{name}.prefab");
        Object.DestroyImmediate(go);
        return prefab;
    }

    static Projectile MakeShot(string name, string sheetName, Vector2 sizePx, Vector2 offsetPx, float speed, float damage, GameObject hit, float ppu)
    {
        var ctrl = FindAsset<AnimatorController>(sheetName);
        var tex = FindAsset<Texture2D>(sheetName);
        if (ctrl == null || tex == null) return null;

        var go = new GameObject(name);
        var sr = go.AddComponent<SpriteRenderer>(); sr.sortingOrder = 6;
        var first = AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GetAssetPath(tex)).OfType<Sprite>().OrderBy(s => s.name).FirstOrDefault();
        if (first) sr.sprite = first;
        go.AddComponent<Animator>().runtimeAnimatorController = ctrl;

        var col = go.AddComponent<BoxCollider2D>();
        col.isTrigger = true; col.size = sizePx / ppu; col.offset = offsetPx / ppu;

        var rb = go.AddComponent<Rigidbody2D>(); rb.bodyType = RigidbodyType2D.Kinematic; rb.gravityScale = 0f;

        var p = go.AddComponent<Projectile>();
        p.speed = speed; p.damage = damage; p.lifetime = 1.5f; p.hitEffect = hit;
        int player = LayerMask.GetMask("Player");
        p.hitMask = ~player;                           // acerta tudo, menos a layer "Player" (se existir)

        var prefab = PrefabUtility.SaveAsPrefabAsset(go, $"{OutDir}/{name}.prefab");
        Object.DestroyImmediate(go);
        return prefab.GetComponent<Projectile>();
    }

    static T FindAsset<T>(string name) where T : Object
    {
        string filter = typeof(T) == typeof(AnimatorController) ? "t:AnimatorController " + name : "t:" + typeof(T).Name + " " + name;
        foreach (var guid in AssetDatabase.FindAssets(filter))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (System.IO.Path.GetFileNameWithoutExtension(path) == name)
                return AssetDatabase.LoadAssetAtPath<T>(path);
        }
        return null;
    }
}
#endif
