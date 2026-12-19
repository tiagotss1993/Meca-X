#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using static X8BuildKit;

/// <summary>
/// Tools > X8 > Ligar armas no Player selecionado.
/// Selecione o Player (cena ou prefab aberto) e rode: atribui os prefabs do Buster e configura o que fica no próprio Player:
///   PlayerController2D.shotPrefabs = [Lemon, Medium, Charged]
///   X8PlayerArmor.hermesShots = [Lemon, Medium, Charged, Triad]   icarusShots = [IcarusLemon, Medium, Charged, Laser]
///   X8AltFire.lemon / icarusLemon (+ player/armor)
///   X8FireDashWeapon.groundMask = Ground
///   X8XDriveWeapon.activateSound = AudioSource com "MM_Equip"
/// </summary>
public static class X8PlayerWeaponWiring
{
    [MenuItem("Tools/X8/Ligar armas no Player selecionado")]
    public static void Wire()
    {
        var go = Selection.activeGameObject;
        if (!go) { Debug.LogWarning("X8: selecione o Player (GameObject) antes."); return; }
        BeginReport();
        var root = go.transform.root.gameObject;

        Projectile P_(string n) { var g = AssetDatabase.LoadAssetAtPath<GameObject>(X8BusterPrefabBuilder.Dir + "/" + n + ".prefab"); if (!g) { Miss("prefab do Buster '" + n + "' (rode Criar prefabs do Buster)"); return null; } return g.GetComponent<Projectile>(); }
        Projectile lemon = P_("Lemon"), icarus = P_("IcarusLemon"), med = P_("Medium"), chg = P_("Charged"), triad = P_("Triad"), laser = P_("Laser");

        var pc = root.GetComponentInChildren<PlayerController2D>(true);
        if (pc) { Undo.RecordObject(pc, "X8 shots"); pc.shotPrefabs = new[] { lemon, med, chg }; EditorUtility.SetDirty(pc); }
        else Miss("PlayerController2D no objeto selecionado");

        foreach (var a in root.GetComponentsInChildren<X8PlayerArmor>(true))
        {
            Undo.RecordObject(a, "X8 armor shots");
            a.hermesShots = new[] { lemon, med, chg, triad };
            a.icarusShots = new[] { icarus, med, chg, laser };
            EditorUtility.SetDirty(a);
        }
        foreach (var f in root.GetComponentsInChildren<X8AltFire>(true))
        {
            Undo.RecordObject(f, "X8 altfire");
            f.lemon = lemon; f.icarusLemon = icarus;
            if (!f.player) f.player = pc;
            if (!f.armor) f.armor = root.GetComponentInChildren<X8PlayerArmor>(true);
            EditorUtility.SetDirty(f);
        }
        foreach (var fd in root.GetComponentsInChildren<X8FireDashWeapon>(true)) { Undo.RecordObject(fd, "X8 firedash"); fd.groundMask = GroundMask; EditorUtility.SetDirty(fd); }
        foreach (var xd in root.GetComponentsInChildren<X8XDriveWeapon>(true))
        {
            if (xd.activateSound == null)
            {
                Undo.RegisterFullObjectHierarchyUndo(xd.gameObject, "X8 xdrive");
                xd.activateSound = Audio(xd.gameObject, "activate", "MM_Equip");
            }
            EditorUtility.SetDirty(xd);
        }
        if (root.scene.IsValid()) UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(root.scene);
        AssetDatabase.SaveAssets();
        EndReport("ligar armas no Player");
    }
}
#endif
