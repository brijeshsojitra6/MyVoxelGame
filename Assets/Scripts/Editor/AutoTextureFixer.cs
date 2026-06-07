using UnityEngine;
using UnityEditor;

[InitializeOnLoad]
public class AutoTextureFixer
{
    static AutoTextureFixer()
    {
        EditorApplication.delayCall += CheckAndFixTexture;
    }

    private static void CheckAndFixTexture()
    {
        string path = "Assets/Art/Block/TextureAtlas.png";
        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
        
        if (importer != null)
        {
            bool needsReimport = false;

            if (importer.mipmapEnabled)
            {
                importer.mipmapEnabled = false;
                needsReimport = true;
            }

            if (importer.filterMode != FilterMode.Point)
            {
                importer.filterMode = FilterMode.Point;
                needsReimport = true;
            }

            if (importer.textureCompression != TextureImporterCompression.Uncompressed)
            {
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                needsReimport = true;
            }

            if (needsReimport)
            {
                importer.SaveAndReimport();
                Debug.Log("AutoTextureFixer: Automatically fixed TextureAtlas settings (Disabled Mipmaps, set Point filter).");
            }
        }
    }
}
