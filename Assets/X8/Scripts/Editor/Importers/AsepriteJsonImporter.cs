#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.U2D.Sprites;
using UnityEngine;

/// <summary>
/// Importa o export do Aseprite (PNG + JSON) usado pelo Mega-Man-X8-16-bit:
///  - configura o PNG como sprite sheet pixel-art (Point, sem compressão, PPU configurável);
///  - fatia os sprites usando as posições do JSON (um sprite por retângulo único);
///  - cria um AnimationClip por TAG (nome da tag = nome da animação do Godot) respeitando
///    a duração de cada frame (ms) e a direção (forward / reverse / pingpong);
///  - aplica o flag de loop que o conversor leu do .res do Godot (meta.godotAnimations);
///  - cria um AnimatorController com um estado por clip (nome do estado = nome da tag).
///
/// Uso: selecione um ou mais .json (ou uma pasta) e use  Tools > X8 > Aseprite JSON Importer.
/// Os JSON devem ter sido gerados por Tools/convert_sprites.py.
/// Reimportar é seguro: IDs de sprites, clips e controller são preservados (referências não quebram).
/// </summary>
public class AsepriteJsonImporter : EditorWindow
{
    // ------------------------------------------------------------------ JSON
    [Serializable] class AseRect { public int x, y, w, h; }
    [Serializable] class AseSize { public int w, h; }
    [Serializable] class AseFrame { public string filename; public AseRect frame; public int duration; }
    [Serializable] class AseTag { public string name; public int from; public int to; public string direction; }
    [Serializable] class GodotAnim { public string name; public bool loop; public float fps; }
    [Serializable] class AseMeta { public string image; public AseSize size; public AseTag[] frameTags; public GodotAnim[] godotAnimations; }
    [Serializable] class AseSheet { public AseFrame[] frames; public AseMeta meta; }

    public enum PivotMode { Center, BottomCenter, TopCenter }

    // ------------------------------------------------------------------ Opções (salvas)
    static int Ppu { get => EditorPrefs.GetInt("X8Ase.ppu", 16); set => EditorPrefs.SetInt("X8Ase.ppu", value); }
    static PivotMode Pivot { get => (PivotMode)EditorPrefs.GetInt("X8Ase.pivot", 0); set => EditorPrefs.SetInt("X8Ase.pivot", (int)value); }
    static string RendererPath { get => EditorPrefs.GetString("X8Ase.path", ""); set => EditorPrefs.SetString("X8Ase.path", value); }
    static bool CreateController { get => EditorPrefs.GetBool("X8Ase.ctrl", true); set => EditorPrefs.SetBool("X8Ase.ctrl", value); }
    static string DefaultLoopNames { get => EditorPrefs.GetString("X8Ase.loops", "idle,walk,talk,crouch_talk,weak"); set => EditorPrefs.SetString("X8Ase.loops", value); }

    [MenuItem("Tools/X8/Aseprite JSON Importer")]
    static void Open() => GetWindow<AsepriteJsonImporter>("X8 Aseprite");

    void OnGUI()
    {
        EditorGUILayout.LabelField("Opções", EditorStyles.boldLabel);
        Ppu = EditorGUILayout.IntField(new GUIContent("Pixels Per Unit", "Deve ser o mesmo pixelsPerUnit do PlayerController2D e da câmera."), Mathf.Max(1, Ppu));
        Pivot = (PivotMode)EditorGUILayout.EnumPopup(new GUIContent("Pivot", "O Godot centraliza o AnimatedSprite no nó: Center é o equivalente."), Pivot);
        RendererPath = EditorGUILayout.TextField(new GUIContent("Caminho do SpriteRenderer", "Vazio = o Animator fica no mesmo objeto do SpriteRenderer. Ex.: 'Visual' se for um filho."), RendererPath);
        CreateController = EditorGUILayout.Toggle("Criar AnimatorController", CreateController);
        DefaultLoopNames = EditorGUILayout.TextField(new GUIContent("Loops (se não houver .res)", "Nomes separados por vírgula. Só usado quando o JSON não trouxe o loop do Godot."), DefaultLoopNames);

        EditorGUILayout.Space();
        EditorGUILayout.HelpBox("Selecione um ou mais arquivos .json (ou uma pasta) no Project e clique em Importar.", MessageType.Info);
        if (GUILayout.Button("Importar seleção", GUILayout.Height(30))) ImportSelection();
    }

    [MenuItem("Assets/X8/Import Aseprite JSON")]
    static void ImportSelection()
    {
        var jsons = new List<string>();
        foreach (var o in Selection.objects)
        {
            string p = AssetDatabase.GetAssetPath(o);
            if (string.IsNullOrEmpty(p)) continue;
            if (AssetDatabase.IsValidFolder(p))
                jsons.AddRange(Directory.GetFiles(p, "*.json", SearchOption.AllDirectories).Select(s => s.Replace('\\', '/')));
            else if (p.EndsWith(".json", StringComparison.OrdinalIgnoreCase)) jsons.Add(p);
        }
        if (jsons.Count == 0) { Debug.LogWarning("X8 Aseprite: nada selecionado."); return; }

        int ok = 0;
        try
        {
            // 1ª fase: configurar/fatiar texturas (cada uma é reimportada na hora)
            var done = new List<(string json, AseSheet sheet)>();
            for (int i = 0; i < jsons.Count; i++)
            {
                EditorUtility.DisplayProgressBar("X8 Aseprite - sprites", jsons[i], (i + 0.5f) / jsons.Count);
                var sheet = Load(jsons[i]);
                if (sheet == null) continue;
                if (SliceTexture(jsons[i], sheet)) done.Add((jsons[i], sheet));
            }

            // 2ª fase: clips + controller
            for (int i = 0; i < done.Count; i++)
            {
                EditorUtility.DisplayProgressBar("X8 Aseprite - animações", done[i].json, (i + 0.5f) / done.Count);
                try { BuildAnimations(done[i].json, done[i].sheet); ok++; }
                catch (Exception e) { Debug.LogError($"X8 Aseprite: {done[i].json}: {e}"); }
            }
        }
        finally
        {
            EditorUtility.ClearProgressBar();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }
        Debug.Log($"X8 Aseprite: {ok} sprite sheet(s) importado(s).");
    }

    static AseSheet Load(string jsonPath)
    {
        try
        {
            var sheet = JsonUtility.FromJson<AseSheet>(File.ReadAllText(jsonPath));
            if (sheet == null || sheet.frames == null || sheet.frames.Length == 0 || sheet.meta == null || string.IsNullOrEmpty(sheet.meta.image))
                return null;
            return sheet;
        }
        catch { return null; }
    }

    static string TexturePath(string jsonPath, AseSheet s) =>
        Path.Combine(Path.GetDirectoryName(jsonPath) ?? "", s.meta.image).Replace('\\', '/');

    static string RectKey(AseRect r) => $"{r.x},{r.y},{r.w},{r.h}";

    // ------------------------------------------------------------------ Fatiar o PNG
    static bool SliceTexture(string jsonPath, AseSheet sheet)
    {
        string texPath = TexturePath(jsonPath, sheet);
        var importer = AssetImporter.GetAtPath(texPath) as TextureImporter;
        if (importer == null) { Debug.LogWarning($"X8 Aseprite: PNG não encontrado/importado: {texPath}"); return false; }

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Multiple;
        importer.spritePixelsPerUnit = Ppu;
        importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.maxTextureSize = 8192;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.SaveAndReimport();

        var factory = new SpriteDataProviderFactories();
        factory.Init();
        var dp = factory.GetSpriteEditorDataProviderFromObject(importer);
        dp.InitSpriteEditorDataProvider();

        // preserva IDs existentes (por nome) para não quebrar referências
        var idByName = new Dictionary<string, GUID>();
        foreach (var r in dp.GetSpriteRects()) idByName[r.name] = r.spriteID;

        string baseName = Path.GetFileNameWithoutExtension(texPath);
        int texH = sheet.meta.size != null && sheet.meta.size.h > 0 ? sheet.meta.size.h : 0;
        if (texH == 0) { Debug.LogWarning($"X8 Aseprite: meta.size ausente em {jsonPath}"); return false; }

        var seen = new HashSet<string>();
        var rects = new List<SpriteRect>();
        for (int i = 0; i < sheet.frames.Length; i++)
        {
            var f = sheet.frames[i].frame;
            if (!seen.Add(RectKey(f))) continue;                    // frame repetido compartilha o mesmo sprite
            string name = SpriteName(baseName, i);
            var sr = new SpriteRect
            {
                name = name,
                spriteID = idByName.TryGetValue(name, out var id) ? id : GUID.Generate(),
                rect = new Rect(f.x, texH - f.y - f.h, f.w, f.h),    // Aseprite: y de cima; Unity: y de baixo
                alignment = Pivot == PivotMode.Center ? SpriteAlignment.Center
                          : Pivot == PivotMode.BottomCenter ? SpriteAlignment.BottomCenter : SpriteAlignment.TopCenter,
                pivot = Pivot == PivotMode.Center ? new Vector2(0.5f, 0.5f)
                      : Pivot == PivotMode.BottomCenter ? new Vector2(0.5f, 0f) : new Vector2(0.5f, 1f)
            };
            rects.Add(sr);
        }
        dp.SetSpriteRects(rects.ToArray());

        var names = dp.GetDataProvider<ISpriteNameFileIdDataProvider>();
        names.SetNameFileIdPairs(rects.Select(r => new SpriteNameFileIdPair(r.name, r.spriteID)).ToList());
        dp.Apply();
        importer.SaveAndReimport();
        return true;
    }

    static string SpriteName(string baseName, int frameIndex) => $"{baseName}_{frameIndex:000}";

    // ------------------------------------------------------------------ Clips + Controller
    static void BuildAnimations(string jsonPath, AseSheet sheet)
    {
        string texPath = TexturePath(jsonPath, sheet);
        string baseName = Path.GetFileNameWithoutExtension(texPath);
        string outDir = Path.Combine(Path.GetDirectoryName(jsonPath) ?? "", baseName + "_Unity").Replace('\\', '/');
        if (!AssetDatabase.IsValidFolder(outDir))
            AssetDatabase.CreateFolder(Path.GetDirectoryName(outDir).Replace('\\', '/'), baseName + "_Unity");

        var spriteByName = AssetDatabase.LoadAllAssetsAtPath(texPath).OfType<Sprite>().ToDictionary(s => s.name, s => s);

        // frame -> sprite (frames com o mesmo retângulo usam o sprite do primeiro)
        var firstByRect = new Dictionary<string, int>();
        var spriteOfFrame = new Sprite[sheet.frames.Length];
        for (int i = 0; i < sheet.frames.Length; i++)
        {
            string key = RectKey(sheet.frames[i].frame);
            if (!firstByRect.TryGetValue(key, out int first)) { first = i; firstByRect[key] = i; }
            spriteByName.TryGetValue(SpriteName(baseName, first), out spriteOfFrame[i]);
        }

        // tags (sem tag nenhuma => um clip "default" com tudo)
        var tags = sheet.meta.frameTags != null && sheet.meta.frameTags.Length > 0
            ? sheet.meta.frameTags.ToList()
            : new List<AseTag> { new AseTag { name = "default", from = 0, to = sheet.frames.Length - 1, direction = "forward" } };

        // tags com o mesmo nome (ex.: lemon.json tem duas "Tag"): mantém a primeira, como um nome só por animação
        var uniq = new List<AseTag>();
        foreach (var tg in tags)
        {
            if (uniq.Any(u => u.name == tg.name)) { Debug.LogWarning($"X8 Aseprite: tag duplicada '{tg.name}' em {jsonPath}; usando a primeira."); continue; }
            uniq.Add(tg);
        }
        tags = uniq;

        var loopByName = new Dictionary<string, bool>();
        if (sheet.meta.godotAnimations != null)
            foreach (var g in sheet.meta.godotAnimations) loopByName[g.name] = g.loop;
        var fallbackLoops = new HashSet<string>(DefaultLoopNames.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries).Select(s => s.Trim()));

        var clips = new List<AnimationClip>();
        foreach (var tag in tags)
        {
            bool loop = loopByName.TryGetValue(tag.name, out bool l) ? l : (sheet.meta.godotAnimations != null && sheet.meta.godotAnimations.Length > 0 ? false : fallbackLoops.Contains(tag.name));
            var clip = MakeClip(outDir, tag, sheet, spriteOfFrame, loop);
            if (clip != null) clips.Add(clip);
        }

        if (!CreateController) return;

        string ctrlPath = $"{outDir}/{baseName}.controller";
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ctrlPath)
                         ?? AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);
        var sm = controller.layers[0].stateMachine;
        foreach (var cs in sm.states.ToArray()) sm.RemoveState(cs.state);

        AnimatorState defaultState = null;
        int col = 0;
        foreach (var clip in clips)
        {
            var st = sm.AddState(clip.name, new Vector3(300 + (col % 4) * 220, (col / 4) * 60, 0));
            st.motion = clip;
            st.writeDefaultValues = true;
            if (defaultState == null || clip.name == "idle") defaultState = st;
            col++;
        }
        if (defaultState != null) sm.defaultState = defaultState;
        EditorUtility.SetDirty(controller);
    }

    static AnimationClip MakeClip(string outDir, AseTag tag, AseSheet sheet, Sprite[] spriteOfFrame, bool loop)
    {
        // sequência de frames conforme a direção da tag
        var seq = new List<int>();
        int a = Mathf.Clamp(tag.from, 0, sheet.frames.Length - 1), b = Mathf.Clamp(tag.to, 0, sheet.frames.Length - 1);
        string dir = string.IsNullOrEmpty(tag.direction) ? "forward" : tag.direction;
        if (dir == "reverse") for (int i = b; i >= a; i--) seq.Add(i);
        else
        {
            for (int i = a; i <= b; i++) seq.Add(i);
            if (dir == "pingpong") for (int i = b - 1; i > a; i--) seq.Add(i);
        }
        if (seq.Count == 0) return null;

        string safe = string.Concat(tag.name.Select(c => Path.GetInvalidFileNameChars().Contains(c) ? '_' : c));
        string path = $"{outDir}/{safe}.anim";
        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        bool isNew = clip == null;
        if (isNew) clip = new AnimationClip();
        else clip.ClearCurves();
        clip.name = tag.name;
        clip.frameRate = 60f;

        var keys = new List<ObjectReferenceKeyframe>();
        float t = 0f;
        foreach (int fi in seq)
        {
            keys.Add(new ObjectReferenceKeyframe { time = t, value = spriteOfFrame[fi] });
            t += Mathf.Max(1, sheet.frames[fi].duration) / 1000f;
        }
        // chave final repetida: segura o último frame pela duração dele
        keys.Add(new ObjectReferenceKeyframe { time = t, value = spriteOfFrame[seq[seq.Count - 1]] });

        var binding = EditorCurveBinding.PPtrCurve(RendererPath, typeof(SpriteRenderer), "m_Sprite");
        AnimationUtility.SetObjectReferenceCurve(clip, binding, keys.ToArray());

        var settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = loop;
        AnimationUtility.SetAnimationClipSettings(clip, settings);

        if (isNew) AssetDatabase.CreateAsset(clip, path);
        else EditorUtility.SetDirty(clip);
        return clip;
    }
}
#endif
