
using UnityEditor;
using UnityEngine;
using System;

public class ConfigureAllSprites
{
    [MenuItem("Tools/Sprites/Find And Configure All PNGs")]
    public static void Configure()
    {
        string[] guids = AssetDatabase.FindAssets(
            "t:Texture2D",
            new[] { "Assets" }
        );

        int checkedCount = 0;
        int modifiedCount = 0;

        try
        {
            AssetDatabase.StartAssetEditing();

            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);

                if (!path.EndsWith(
                    ".png",
                    StringComparison.OrdinalIgnoreCase))
                    continue;

                checkedCount++;

                TextureImporter importer =
                    AssetImporter.GetAtPath(path) as TextureImporter;

                if (importer == null)
                    continue;

                bool needsUpdate =
                    importer.filterMode != FilterMode.Point ||
                    importer.textureCompression !=
                        TextureImporterCompression.Uncompressed ||
                    importer.spritePixelsPerUnit != 16;

                if (!needsUpdate)
                    continue;

                importer.filterMode = FilterMode.Point;

                importer.textureCompression =
                    TextureImporterCompression.Uncompressed;

                importer.spritePixelsPerUnit = 16;

                modifiedCount++;

                importer.SaveAndReimport();

                Debug.Log("Sprite corrigido: " + path);
            }
        }
        finally
        {
            AssetDatabase.StopAssetEditing();
        }

        Debug.Log(
            $"Verificação concluída!\n" +
            $"PNGs encontrados: {checkedCount}\n" +
            $"PNGs alterados: {modifiedCount}"
        );
    }
}
