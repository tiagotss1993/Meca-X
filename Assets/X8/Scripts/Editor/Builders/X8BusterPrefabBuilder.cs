#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Tools > X8 > Criar prefabs do Buster (esqueleto): Lemon, IcarusLemon, Medium, Charged, Triad (Triple), AuxHeavy e Laser
/// em Assets/X8/Prefabs/Weapons/Buster, com colliders e valores do Godot. Faltam sprites/animações. Configure hitMask/groundMask.
/// Depois: PlayerController2D.shotPrefabs = [Lemon, Medium, Charged]; X8PlayerArmor.hermesShots = [Lemon, Medium, Charged, Triad];
/// icarusShots = [IcarusLemon, Medium, Charged, Laser]; X8AltFire.lemon = Lemon, icarusLemon = IcarusLemon.
/// </summary>
public static class X8BusterPrefabBuilder
{
    const string Dir = "Assets/X8/Prefabs/Weapons/Buster";
    const float P = 1f / 16f;

    [MenuItem("Tools/X8/Criar prefabs do Buster (esqueleto)")]
    public static void Build()
    {
        Directory.CreateDirectory(Dir);

        var lemon = Shot("Lemon", new Vector2(30, 22), new Vector2(1, 0), 360f, 1f, 1f, 1f, false, true, 0.2f);
        lemon.GetComponent<X8BusterShot>().randomizeFirstFrame = true;
        var icarusLemon = Shot("IcarusLemon", new Vector2(30, 26), new Vector2(1, 0), 360f, 4f, 1.15f, 3f, false, true, 0.2f);
        var medium = Shot("Medium", new Vector2(30, 32), new Vector2(1, 0), 360f, 5f, 5f, 10f, true, true, 0.4f);
        var charged = Shot("Charged", new Vector2(34, 36), new Vector2(3, 0), 420f, 10f, 10f, 15f, true, false, 0.4f);

        var aux = Shot("AuxHeavy", new Vector2(34, 38), new Vector2(3, 0), 350f, 10f, 5f, 20f, true, false, 0.4f, typeof(X8AuxHeavyBuster));
        var triad = Shot("Triad", new Vector2(46, 38), new Vector2(9, 0), 350f, 15f, 12f, 20f, true, false, 0.6f, typeof(X8TripleBuster));
        triad.GetComponent<X8TripleBuster>().auxiliary = aux.GetComponent<X8AuxHeavyBuster>();
        EditorUtility.SetDirty(triad);

        var go = new GameObject("Laser");
        go.AddComponent<SpriteRenderer>();
        var bc = go.AddComponent<BoxCollider2D>(); bc.size = new Vector2(703, 34) * P; bc.offset = new Vector2(313.5f, 0) * P; bc.isTrigger = true;
        var rb = go.AddComponent<Rigidbody2D>(); rb.bodyType = RigidbodyType2D.Kinematic; rb.gravityScale = 0;
        var l = go.AddComponent<X8LaserBuster>(); l.damage = 2f; l.popInTime = 0f;
        Save(go, "Laser");
        AssetDatabase.SaveAssets();
        Debug.Log("X8: prefabs do Buster criados em " + Dir);
    }

    static GameObject Shot(string name, Vector2 sizePx, Vector2 offPx, float speedPx, float dmg, float dmgBoss, float dmgWeak,
                           bool pierce, bool deflectable, float outside, System.Type type = null)
    {
        var go = new GameObject(name);
        go.AddComponent<SpriteRenderer>();
        var bc = go.AddComponent<BoxCollider2D>(); bc.size = sizePx * P; bc.offset = new Vector2(offPx.x, -offPx.y) * P; bc.isTrigger = true;
        var rb = go.AddComponent<Rigidbody2D>(); rb.bodyType = RigidbodyType2D.Kinematic; rb.gravityScale = 0;
        var s = (X8BusterShot)go.AddComponent(type ?? typeof(X8BusterShot));
        s.speed = speedPx; s.damage = dmg; s.damageToBosses = dmgBoss; s.damageToWeakness = dmgWeak;
        s.pierceKills = pierce; s.deflectable = deflectable; s.timeOutsideScreen = outside;
        s.popInTime = name == "Lemon" ? 0.016f : 0.048f;
        return Save(go, name);
    }

    static GameObject Save(GameObject go, string name)
    {
        var prefab = PrefabUtility.SaveAsPrefabAsset(go, $"{Dir}/{name}.prefab");
        Object.DestroyImmediate(go);
        return prefab;
    }
}
#endif
