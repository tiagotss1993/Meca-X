#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using Object = UnityEngine.Object;

/// <summary>
/// Ferramentas compartilhadas pelos builders de prefabs/armas (X8BossWeaponPrefabBuilder, X8BusterPrefabBuilder,
/// X8WeaponAssetBuilder). Tudo é procurado POR NOME no projeto (não importa em que pasta você deixou o arquivo):
///   - sprite sheets: Nome.json + Nome.png  (rodamos o AsepriteJsonImporter sozinho se ainda não houver Nome_Unity/*.anim)
///   - sons: AudioClip pelo nome do arquivo (sem extensão)
///   - layers: "Ground", "Hit", "Player" (Project Settings > Tags and Layers)
/// Tudo o que não for encontrado entra no relatório final (Console) em vez de quebrar o builder.
/// </summary>
public static class X8BuildKit
{
    public const float P = 1f / 16f;                                   // pixels -> unidades (PPU 16)
    public const string AnimatorDir = "Assets/X8/Prefabs/Weapons/Animators";
    public const string MaterialDir = "Assets/X8/Prefabs/Weapons/Materials";

    static readonly List<string> missing = new List<string>();
    static readonly List<string> notes = new List<string>();

    // ------------------------------------------------------------------ relatório
    public static void BeginReport() { missing.Clear(); notes.Clear(); }
    public static void Miss(string what) { if (!missing.Contains(what)) missing.Add(what); }
    public static void Note(string what) { notes.Add(what); }
    public static void EndReport(string title)
    {
        if (missing.Count == 0) Debug.Log("X8 [" + title + "]: concluído, nada faltando.");
        else Debug.LogWarning("X8 [" + title + "]: concluído, mas faltam " + missing.Count + " item(ns) no projeto:\n - " + string.Join("\n - ", missing));
        foreach (var n in notes) Debug.Log("X8: " + n);
    }

    // ------------------------------------------------------------------ pastas
    public static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }

    // ------------------------------------------------------------------ busca por nome
    /// <summary>Acha um asset pelo nome exato (sem extensão). 'prefer' = pedaços de caminho que desempatam.</summary>
    public static string FindPath(string name, string typeFilter, string ext = null, params string[] prefer)
    {
        if (string.IsNullOrEmpty(name)) return null;
        var hits = new List<string>();
        foreach (var g in AssetDatabase.FindAssets(name + " " + typeFilter))
        {
            string p = AssetDatabase.GUIDToAssetPath(g);
            if (Path.GetFileNameWithoutExtension(p) != name) continue;
            if (ext != null && !p.EndsWith(ext, StringComparison.OrdinalIgnoreCase)) continue;
            if (!p.StartsWith("Assets/")) continue;
            hits.Add(p);
        }
        if (hits.Count == 0) return null;
        foreach (var pf in prefer ?? new string[0])
        {
            var m = hits.FirstOrDefault(h => h.Replace('\\', '/').Contains(pf));
            if (m != null) return m;
        }
        return hits.OrderBy(h => h.Length).First();
    }

    public static AudioClip Clip(string name)
    {
        if (string.IsNullOrEmpty(name)) return null;
        string p = FindPath(name, "t:AudioClip", null, "/Weapons/");
        if (p == null) { Miss("som '" + name + "'"); return null; }
        return AssetDatabase.LoadAssetAtPath<AudioClip>(p);
    }

    public static Texture2D Tex(string name, bool required = true, params string[] prefer)
    {
        string p = FindPath(name, "t:Texture2D", null, prefer);
        if (p == null) { if (required) Miss("textura '" + name + "'"); return null; }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(p);
    }

    public static GameObject PrefabByName(string name, params string[] prefer)
    {
        string p = FindPath(name, "t:Prefab", ".prefab", prefer);
        return p == null ? null : AssetDatabase.LoadAssetAtPath<GameObject>(p);
    }

    /// <summary>Primeiro Sprite de um PNG (garante que o PNG está importado como Sprite, ponto, PPU 16).</summary>
    public static Sprite SpriteOf(string textureName, params string[] prefer)
    {
        string p = FindPath(textureName, "t:Texture2D", null, prefer);
        if (p == null) { Miss("sprite '" + textureName + "'"); return null; }
        var imp = AssetImporter.GetAtPath(p) as TextureImporter;
        if (imp != null && (imp.textureType != TextureImporterType.Sprite || imp.filterMode != FilterMode.Point))
        {
            imp.textureType = TextureImporterType.Sprite;
            if (imp.spriteImportMode == SpriteImportMode.None) imp.spriteImportMode = SpriteImportMode.Single;
            imp.spritePixelsPerUnit = 16; imp.filterMode = FilterMode.Point; imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.SaveAndReimport();
        }
        return AssetDatabase.LoadAllAssetsAtPath(p).OfType<Sprite>().OrderBy(s => s.name).FirstOrDefault();
    }

    // ------------------------------------------------------------------ layers
    public static LayerMask Mask(params string[] layers)
    {
        int m = 0;
        foreach (var l in layers)
        {
            int i = LayerMask.NameToLayer(l);
            if (i < 0) Miss("layer '" + l + "' (Project Settings > Tags and Layers)");
            else m |= 1 << i;
        }
        return m;
    }
    public static LayerMask HitMask => Mask("Ground", "Hit");
    public static LayerMask GroundMask => Mask("Ground");
    public static LayerMask PlayerMask => Mask("Player");

    /// <summary>
    /// Aplica as máscaras em TODO o prefab: Projectile.hitMask = Ground+Hit, X8PlayerProjectile.groundMask = Ground,
    /// playerMask (CrystalWall, plataformas) = Player, X8TargetTracker.targetMask = Hit (inimigos).
    /// </summary>
    public static void ApplyMasks(GameObject root)
    {
        LayerMask hit = HitMask, ground = GroundMask, player = PlayerMask, enemy = Mask("Hit");
        foreach (var p in root.GetComponentsInChildren<Projectile>(true))
        {
            p.hitMask = hit;
            var pp = p as X8PlayerProjectile; if (pp) pp.groundMask = ground;
        }
        foreach (var w in root.GetComponentsInChildren<X8CrystalWall>(true)) w.playerMask = player;
        foreach (var t in root.GetComponentsInChildren<X8PlatformTrigger>(true)) t.playerMask = player;
        foreach (var b in root.GetComponentsInChildren<X8BlastPlatform>(true)) b.playerMask = player;
        foreach (var t in root.GetComponentsInChildren<X8TargetTracker>(true)) t.targetMask = enemy;
    }

    // ------------------------------------------------------------------ sprite sheets / animações
    static string JsonPath(string sheet, params string[] prefer)
    {
        foreach (var g in AssetDatabase.FindAssets(sheet + " t:TextAsset"))
        {
            string p = AssetDatabase.GUIDToAssetPath(g);
            if (Path.GetFileNameWithoutExtension(p) == sheet && p.EndsWith(".json", StringComparison.OrdinalIgnoreCase) && p.StartsWith("Assets/"))
                return p;
        }
        return null;
    }

    static string UnityDirOf(string jsonPath, string sheet) => Path.Combine(Path.GetDirectoryName(jsonPath) ?? "", sheet + "_Unity").Replace('\\', '/');

    static List<AnimationClip> LoadClips(string sheet, params string[] prefer)
    {
        string json = JsonPath(sheet, prefer);
        if (json == null) return null;
        string dir = UnityDirOf(json, sheet);
        if (!AssetDatabase.IsValidFolder(dir)) return null;
        var clips = AssetDatabase.FindAssets("t:AnimationClip", new[] { dir })
            .Select(g => AssetDatabase.LoadAssetAtPath<AnimationClip>(AssetDatabase.GUIDToAssetPath(g))).Where(c => c != null).ToList();
        return clips.Count > 0 ? clips : null;
    }

    /// <summary>Importa (fatia o PNG e cria os .anim) todas as sheets que ainda não foram importadas. Usa o AsepriteJsonImporter.</summary>
    public static void PrepareSheets(IEnumerable<string> sheets)
    {
        var todo = new List<Object>();
        foreach (var s in sheets.Distinct())
        {
            string json = JsonPath(s);
            if (json == null) continue;                    // será reportado em Controller()
            if (LoadClips(s) != null) continue;
            var ta = AssetDatabase.LoadAssetAtPath<TextAsset>(json);
            if (ta) todo.Add(ta);
        }
        if (todo.Count == 0) return;

        var type = AppDomain.CurrentDomain.GetAssemblies().SelectMany(a => { try { return a.GetTypes(); } catch { return new Type[0]; } }).FirstOrDefault(t => t.Name == "AsepriteJsonImporter");
        var m = type != null ? type.GetMethod("ImportSelection", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public) : null;
        if (m == null) { foreach (var t in todo) Miss("importer: não achei AsepriteJsonImporter para importar " + t.name + ".json"); return; }

        var old = Selection.objects;
        try { Selection.objects = todo.ToArray(); m.Invoke(null, null); }
        finally { Selection.objects = old; }
        AssetDatabase.Refresh();
    }

    /// <summary>
    /// Cria (ou atualiza) um Animator Controller DEDICADO ao prefab: um estado por animação da sheet (nome = tag do JSON),
    /// com 'defaultState' como estado inicial. Fica em Assets/X8/Prefabs/Weapons/Animators/&lt;owner&gt;.controller.
    /// </summary>
    public static AnimatorController Controller(string owner, string sheet, string defaultState = null, params string[] prefer)
    {
        var clips = LoadClips(sheet, prefer);
        if (clips == null)
        {
            Miss(JsonPath(sheet) == null ? "sprite sheet '" + sheet + "' (.json/.png)" : "animações de '" + sheet + "' (rode Assets > X8 > Import Aseprite JSON)");
            return null;
        }
        EnsureFolder(AnimatorDir);
        string path = AnimatorDir + "/" + owner + ".controller";
        var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(path); if (!ctrl) ctrl = AnimatorController.CreateAnimatorControllerAtPath(path);
        var sm = ctrl.layers[0].stateMachine;
        foreach (var cs in sm.states.ToArray()) sm.RemoveState(cs.state);

        AnimatorState def = null, exact = null; int col = 0;
        var states = new List<AnimatorState>();
        foreach (var clip in clips.OrderBy(c => c.name))
        {
            var st = sm.AddState(clip.name, new Vector3(300 + (col % 4) * 220, (col / 4) * 60, 0));
            st.motion = clip; st.writeDefaultValues = true;
            states.Add(st);
            if (clip.name == defaultState) exact = st;
            col++;
        }
        def = exact;
        if (def == null)                                                // fallback: um nome "padrão" comum, senão o primeiro
        {
            foreach (var n in new[] { "default", "loop", "idle", "Tag", " tag" })
            { def = states.FirstOrDefault(s => s.name == n); if (def != null) break; }
            if (def == null && states.Count > 0) def = states[0];
            if (defaultState != null && def != null) Note("estado '" + defaultState + "' não existe em '" + sheet + "'; usando '" + def.name + "' como padrão em " + owner);
        }
        if (def != null) sm.defaultState = def;
        EditorUtility.SetDirty(ctrl);
        return ctrl;
    }

    static Sprite FirstSpriteOf(RuntimeAnimatorController c, string state)
    {
        var ac = c as AnimatorController; if (!ac) return null;
        var st = ac.layers[0].stateMachine.states.Select(s => s.state).FirstOrDefault(s => state == null ? s == ac.layers[0].stateMachine.defaultState : s.name == state)
                 ?? ac.layers[0].stateMachine.defaultState;
        var clip = st != null ? st.motion as AnimationClip : null;
        if (!clip) return null;
        foreach (var b in AnimationUtility.GetObjectReferenceCurveBindings(clip))
        {
            var k = AnimationUtility.GetObjectReferenceCurve(clip, b);
            if (k != null && k.Length > 0) return k[0].value as Sprite;
        }
        return null;
    }

    /// <summary>
    /// Deixa 'go' animado: SpriteRenderer + Animator (ficam no MESMO objeto porque os clips do importador animam o
    /// SpriteRenderer do próprio objeto), controller dedicado e primeiro quadro já aplicado. Devolve o Animator (ou null).
    /// </summary>
    public static Animator Visual(GameObject go, string owner, string sheet, string defaultState = null, int order = 6, params string[] prefer)
    {
        var sr = go.GetComponent<SpriteRenderer>(); if (!sr) sr = go.AddComponent<SpriteRenderer>();
        sr.sortingOrder = order;
        var ctrl = Controller(owner, sheet, defaultState, prefer);
        if (!ctrl) return null;
        var spr = FirstSpriteOf(ctrl, defaultState);
        if (spr) sr.sprite = spr;
        var an = go.GetComponent<Animator>(); if (!an) an = go.AddComponent<Animator>();
        an.runtimeAnimatorController = ctrl;
        return an;
    }

    // ------------------------------------------------------------------ áudio
    public static AudioSource Audio(GameObject parent, string childName, string clipName, bool loop = false, float volume = 1f)
    {
        var g = Child(parent, childName);
        var a = g.AddComponent<AudioSource>();
        a.playOnAwake = false; a.loop = loop; a.volume = volume; a.spatialBlend = 0f;
        a.clip = Clip(clipName);
        return a;
    }

    // ------------------------------------------------------------------ cena / colliders (px do Godot -> unidades Unity)
    public static GameObject Child(GameObject p, string n) { var g = new GameObject(n); g.transform.SetParent(p.transform, false); return g; }

    public static GameObject Make(string name, Type t, bool circle, bool visual = true)
    {
        var root = new GameObject(name);
        if (visual) root.AddComponent<SpriteRenderer>();
        if (circle) root.AddComponent<CircleCollider2D>(); else root.AddComponent<BoxCollider2D>();   // Projectile exige Collider2D
        var rb = root.AddComponent<Rigidbody2D>(); rb.bodyType = RigidbodyType2D.Kinematic; rb.gravityScale = 0;
        root.AddComponent(t);
        return root;
    }
    public static void Circle(CircleCollider2D c, float rPx, Vector2 offPx, bool trig = true) { c.radius = rPx * P; c.offset = new Vector2(offPx.x, -offPx.y) * P; c.isTrigger = trig; }
    public static void Box(BoxCollider2D c, Vector2 sizePx, Vector2 offPx, bool trig = true) { c.size = sizePx * P; c.offset = new Vector2(offPx.x, -offPx.y) * P; c.isTrigger = trig; }
    public static BoxCollider2D AddBox(GameObject g, Vector2 sizePx, Vector2 offPx, bool trig = true) { var c = g.AddComponent<BoxCollider2D>(); Box(c, sizePx, offPx, trig); return c; }
    public static CircleCollider2D AddCircle(GameObject g, float rPx, Vector2 offPx, bool trig = true) { var c = g.AddComponent<CircleCollider2D>(); Circle(c, rPx, offPx, trig); return c; }
    public static void LocalPx(GameObject g, float xPx, float yPxDown) { g.transform.localPosition = new Vector3(xPx * P, -yPxDown * P, 0); }

    public static GameObject Save(GameObject root, string dir, string name)
    {
        EnsureFolder(dir);
        var prefab = PrefabUtility.SaveAsPrefabAsset(root, dir + "/" + name + ".prefab");
        Object.DestroyImmediate(root);
        return prefab;
    }

    /// <summary>Material (asset) para LineRenderer/TrailRenderer: sprite sem iluminação (URP 2D se existir).</summary>
    public static Material SpriteMaterial(string name)
    {
        EnsureFolder(MaterialDir);
        string path = MaterialDir + "/" + name + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat) return mat;
        var sh = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default"); if (!sh) sh = Shader.Find("Sprites/Default");
        mat = new Material(sh);
        AssetDatabase.CreateAsset(mat, path);
        return mat;
    }
}
#endif
