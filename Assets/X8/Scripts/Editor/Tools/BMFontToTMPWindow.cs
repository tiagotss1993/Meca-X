#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore;

public class BMFontToTMPWindow : EditorWindow
{
    private TextAsset fntFile;
    private Texture2D atlasTexture;
    private string assetName = "ImportedBitmapFont";
    private string outputFolder = "Assets/X8/Art/Fonts/Generated";
    private bool copyAtlas = true;

    [MenuItem("Tools/TextMeshPro/Importar BMFont (.fnt + PNG)")]
    private static void Open() => GetWindow<BMFontToTMPWindow>("BMFont para TMP");

    private void OnGUI()
    {
        EditorGUILayout.HelpBox("Importa um BMFont em texto (.fnt) e seu atlas PNG para um TMP Font Asset estático.", MessageType.Info);
        fntFile = (TextAsset)EditorGUILayout.ObjectField("Arquivo .fnt", fntFile, typeof(TextAsset), false);
        atlasTexture = (Texture2D)EditorGUILayout.ObjectField("Atlas PNG", atlasTexture, typeof(Texture2D), false);
        assetName = EditorGUILayout.TextField("Nome do Font Asset", assetName);
        outputFolder = EditorGUILayout.TextField("Pasta de saída", outputFolder);
        copyAtlas = EditorGUILayout.Toggle("Criar cópia do atlas", copyAtlas);
        EditorGUILayout.Space(8);
        using (new EditorGUI.DisabledScope(fntFile == null || atlasTexture == null))
            if (GUILayout.Button("CRIAR TMP FONT ASSET", GUILayout.Height(34))) ImportFont();
    }

    private void ImportFont()
    {
        TMP_FontAsset font = null;
        Material material = null;
        try
        {
            string data = fntFile.text;
            int lineHeight = ReadInt(data, "lineHeight", 0);
            int baseline = ReadInt(data, "base", lineHeight);
            int scaleW = ReadInt(data, "scaleW", atlasTexture.width);
            int scaleH = ReadInt(data, "scaleH", atlasTexture.height);
            string faceName = ReadQuoted(data, "face", assetName);
            if (lineHeight <= 0) throw new Exception("O .fnt não contém lineHeight válido.");
            if (scaleW != atlasTexture.width || scaleH != atlasTexture.height)
                throw new Exception($"Dimensões do .fnt ({scaleW}x{scaleH}) diferentes do PNG ({atlasTexture.width}x{atlasTexture.height}).");

            List<BMChar> chars = ParseChars(data, atlasTexture.width, atlasTexture.height);
            if (chars.Count == 0) throw new Exception("Nenhuma linha 'char id=...' foi encontrada no .fnt.");
            HashSet<int> ids = new HashSet<int>();
            foreach (BMChar c in chars)
                if (!ids.Add(c.id)) throw new Exception("ID de caractere duplicado: " + c.id);

            EnsureFolder(outputFolder);
            string safeName = CleanName(assetName);
            Texture2D atlas = copyAtlas ? CreateAtlasCopy(atlasTexture, outputFolder, safeName + "_Atlas.png") : atlasTexture;
            if (atlas == null) throw new Exception("Não foi possível carregar o atlas.");

            font = ScriptableObject.CreateInstance<TMP_FontAsset>();
            font.name = safeName;
            font.faceInfo = new FaceInfo
            {
                familyName = faceName, styleName = "Regular", pointSize = lineHeight,
                scale = 1f, unitsPerEM = lineHeight, lineHeight = lineHeight,
                ascentLine = baseline, capLine = baseline, meanLine = baseline,
                baseline = 0f, descentLine = baseline - lineHeight,
                underlineOffset = -2f, underlineThickness = 1f,
                strikethroughOffset = baseline * 0.5f, strikethroughThickness = 1f,
                tabWidth = lineHeight * 2f
            };

            font.glyphTable.Clear();
            font.characterTable.Clear();

            foreach (BMChar c in chars)
            {
                // BMFont usa origem no topo; GlyphRect usa origem embaixo.
                int yBottom = atlas.height - c.y - c.height;

                GlyphRect rect = new GlyphRect(
                    c.x, yBottom, c.width, c.height
                );

                GlyphMetrics metrics = new GlyphMetrics(
                    c.width,
                    c.height,
                    c.xOffset,
                    baseline - c.yOffset,
                    c.xAdvance
                );

                Glyph glyph = new Glyph(
                    (uint)c.id,
                    metrics,
                    rect,
                    1,
                    0
                );

                TMP_Character character = new TMP_Character(
                    (uint)c.id,
                    glyph
                );

                font.glyphTable.Add(glyph);
                font.characterTable.Add(character);
            }
        

            font.atlasTextures = new[] { atlas };
            font.atlasPopulationMode = AtlasPopulationMode.Static;

            // Atlas dimensions/padding são propriedades do TMP_FontAsset, não FaceInfo.
            SerializedObject so = new SerializedObject(font);
            SetInt(so, "m_AtlasWidth", atlas.width);
            SetInt(so, "m_AtlasHeight", atlas.height);
            SetInt(so, "m_AtlasPadding", 0);
            SerializedProperty version = so.FindProperty("m_Version");
            if (version != null) version.stringValue = "1.1.0";
            so.ApplyModifiedPropertiesWithoutUndo();

            Shader shader = Shader.Find("TextMeshPro/Bitmap");
            if (shader == null) shader = Shader.Find("TextMeshPro/Mobile/Bitmap");
            if (shader == null) throw new Exception("Shader TextMeshPro/Bitmap não encontrado. Verifique o pacote TextMeshPro.");
            material = new Material(shader) { name = safeName + "_Material", mainTexture = atlas };
            font.material = material;

            // Não chamar ReadFontAssetDefinition(): em assets criados manualmente
            // essa chamada pode entrar em UpgradeFontAsset e gerar NullReferenceException.
            string path = AssetDatabase.GenerateUniqueAssetPath(outputFolder.TrimEnd('/') + "/" + safeName + ".asset");
            AssetDatabase.CreateAsset(font, path);
            AssetDatabase.AddObjectToAsset(material, font);
            EditorUtility.SetDirty(font);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Selection.activeObject = font;
            EditorGUIUtility.PingObject(font);
            EditorUtility.DisplayDialog("Importação concluída", $"Font Asset criado.\nCaracteres: {chars.Count}\nAtlas: {atlas.width}x{atlas.height}\n\n{path}", "OK");
        }
        catch (Exception e)
        {
            Debug.LogException(e);
            if (font != null && string.IsNullOrEmpty(AssetDatabase.GetAssetPath(font))) DestroyImmediate(font);
            if (material != null && string.IsNullOrEmpty(AssetDatabase.GetAssetPath(material))) DestroyImmediate(material);
            EditorUtility.DisplayDialog("Erro ao importar BMFont", e.Message, "OK");
        }
    }

    private static List<BMChar> ParseChars(string data, int atlasW, int atlasH)
    {
        List<BMChar> list = new List<BMChar>();
        foreach (string raw in data.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
        {
            string line = raw.Trim();
            if (!line.StartsWith("char ", StringComparison.Ordinal)) continue;
            BMChar c = new BMChar {
                id = ReadInt(line, "id", -1), x = ReadInt(line, "x", 0), y = ReadInt(line, "y", 0),
                width = ReadInt(line, "width", 0), height = ReadInt(line, "height", 0),
                xOffset = ReadInt(line, "xoffset", 0), yOffset = ReadInt(line, "yoffset", 0),
                xAdvance = ReadInt(line, "xadvance", 0)
            };
            if (c.id < 0) throw new Exception("Linha char sem ID válido: " + line);
            if (c.x < 0 || c.y < 0 || c.width < 0 || c.height < 0 || c.x + c.width > atlasW || c.y + c.height > atlasH)
                throw new Exception("Caractere ID " + c.id + " está fora dos limites do atlas.");
            list.Add(c);
        }
        return list;
    }

    private static int ReadInt(string text, string key, int fallback)
    {
        Match m = Regex.Match(text, @"(?:^|\s)" + Regex.Escape(key) + @"=(-?\d+)");
        return m.Success ? int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture) : fallback;
    }

    private static string ReadQuoted(string text, string key, string fallback)
    {
        Match m = Regex.Match(text, @"(?:^|\s)" + Regex.Escape(key) + @"=""([^""]*)""");
        return m.Success ? m.Groups[1].Value : fallback;
    }

    private static void SetInt(SerializedObject so, string name, int value)
    {
        SerializedProperty p = so.FindProperty(name);
        if (p == null) throw new Exception("Campo serializado do TMP não encontrado: " + name);
        p.intValue = value;
    }

    private static string CleanName(string value)
    {
        string result = string.IsNullOrWhiteSpace(value) ? "ImportedBitmapFont" : value.Trim();
        foreach (char c in Path.GetInvalidFileNameChars()) result = result.Replace(c, '_');
        return result;
    }

    private static void EnsureFolder(string folder)
    {
        folder = folder.Replace('\\', '/').TrimEnd('/');
        if (folder != "Assets" && !folder.StartsWith("Assets/", StringComparison.Ordinal))
            throw new Exception("A pasta de saída deve estar dentro de Assets.");
        string[] parts = folder.Split('/');
        string current = parts[0];
        for (int i = 1; i < parts.Length; i++)
        {
            string next = current + "/" + parts[i];
            if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(current, parts[i]);
            current = next;
        }
    }

    private static Texture2D CreateAtlasCopy(Texture2D source, string folder, string fileName)
    {
        string sourcePath = AssetDatabase.GetAssetPath(source);
        TextureImporter importer = AssetImporter.GetAtPath(sourcePath) as TextureImporter;
        if (importer == null) throw new Exception("O PNG do atlas precisa estar dentro da pasta Assets do projeto.");
        bool wasReadable = importer.isReadable;
        TextureImporterCompression oldCompression = importer.textureCompression;
        bool changed = !wasReadable || oldCompression != TextureImporterCompression.Uncompressed;
        try
        {
            if (changed)
            {
                importer.isReadable = true;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
                source = AssetDatabase.LoadAssetAtPath<Texture2D>(sourcePath);
            }
            string destination = folder.TrimEnd('/') + "/" + fileName;
            File.WriteAllBytes(destination, source.EncodeToPNG());
            AssetDatabase.ImportAsset(destination, ImportAssetOptions.ForceUpdate);
            TextureImporter copy = AssetImporter.GetAtPath(destination) as TextureImporter;
            if (copy != null)
            {
                copy.textureType = TextureImporterType.Default;
                copy.alphaIsTransparency = true;
                copy.isReadable = true;
                copy.mipmapEnabled = false;
                copy.filterMode = FilterMode.Point;
                copy.textureCompression = TextureImporterCompression.Uncompressed;
                copy.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(destination);
        }
        finally
        {
            if (changed)
            {
                importer.isReadable = wasReadable;
                importer.textureCompression = oldCompression;
                importer.SaveAndReimport();
            }
        }
    }

    private class BMChar
    {
        public int id, x, y, width, height, xOffset, yOffset, xAdvance;
    }
}
#endif
