using UnityEngine;
using UnityEditor;

public class TextureFixer
{
    [MenuItem("Hytara/FIX TEXTURES (Click Here)")]
    public static void Fix()
    {
        string[] texNames = {
            "Cobble_stone_block.png",   // 0
            "Dirt.png",                 // 1
            "Grass_block_side.png",     // 2
            "Grass_block_top.png",      // 3
            "Sand.png",                 // 4
            "Sandstone.png",            // 5
            "Water.png",                // 6
            "Stone.png",                // 7
            "Grass_block_bottom.png",   // 8
            "Deepstone.png",            // 9
            "Lava.png",                 // 10
            "Wood_Trunk_Oak_Side.png",  // 11
            "Wood_Trunk_Oak_Top.png",   // 12
            "Plant_Oak_Leaves.png"      // 13
        };
        
        Texture2D first = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Block/" + texNames[0]);
        int tileSize = first != null ? first.width : 16;
        
        int atlasSize = tileSize * 16;
        Texture2D atlas = new Texture2D(atlasSize, atlasSize, TextureFormat.RGBA32, false);
        
        Color32[] clearColors = new Color32[atlasSize * atlasSize];
        atlas.SetPixels32(clearColors);
        
        for(int i=0; i<texNames.Length; i++) {
            string p = "Assets/Art/Block/" + texNames[i];
            TextureImporter imp = AssetImporter.GetAtPath(p) as TextureImporter;
            if(imp != null && !imp.isReadable) {
                imp.isReadable = true;
                imp.SaveAndReimport();
            }
        }
        
        for(int i=0; i<texNames.Length; i++) {
            Texture2D t = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Block/" + texNames[i]);
            if(t != null) {
                int x = (i % 16) * tileSize;
                int y = (15 - (i / 16)) * tileSize;

                if (t.width != tileSize || t.height != tileSize) {
                    RenderTexture rt = new RenderTexture(tileSize, tileSize, 24);
                    RenderTexture.active = rt;
                    Graphics.Blit(t, rt);
                    Texture2D result = new Texture2D(tileSize, tileSize);
                    result.ReadPixels(new Rect(0, 0, tileSize, tileSize), 0, 0);
                    result.Apply();
                    RenderTexture.active = null;
                    rt.Release();
                    atlas.SetPixels(x, y, tileSize, tileSize, result.GetPixels());
                    Object.DestroyImmediate(result);
                } else {
                    atlas.SetPixels(x, y, tileSize, tileSize, t.GetPixels());
                }
            }
        }
        atlas.Apply();
        
        byte[] bytes = atlas.EncodeToPNG();
        System.IO.File.WriteAllBytes(Application.dataPath + "/Art/Block/TextureAtlas.png", bytes);
        AssetDatabase.ImportAsset("Assets/Art/Block/TextureAtlas.png", ImportAssetOptions.ForceUpdate);

        // Fix Texture Bleeding (Lines around blocks)
        TextureImporter atlasImp = AssetImporter.GetAtPath("Assets/Art/Block/TextureAtlas.png") as TextureImporter;
        if(atlasImp != null) {
            atlasImp.filterMode = FilterMode.Point;
            atlasImp.mipmapEnabled = false;
            atlasImp.textureCompression = TextureImporterCompression.Uncompressed;
            atlasImp.SaveAndReimport();
        }
        
        Material mat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Block/VoxelMaterial.mat");
        if (mat == null) {
            mat = new Material(Shader.Find("Standard"));
            AssetDatabase.CreateAsset(mat, "Assets/Art/Block/VoxelMaterial.mat");
        }
        
        bool isURP = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline != null;
        if(isURP) {
            Shader urpShader = Shader.Find("Universal Render Pipeline/Lit");
            if (urpShader != null) {
                mat.shader = urpShader;
                mat.SetFloat("_Smoothness", 0f);
                mat.SetFloat("_Metallic", 0f);
                mat.SetFloat("_AlphaClip", 1f);
                mat.SetFloat("_Cutoff", 0.1f);
                mat.EnableKeyword("_ALPHATEST_ON");
                mat.renderQueue = 2450;
            }
        } else {
            mat.shader = Shader.Find("Standard");
            mat.SetFloat("_Mode", 1);
            mat.SetFloat("_Glossiness", 0f);
            mat.SetFloat("_Metallic", 0f);
            mat.SetFloat("_Cutoff", 0.1f);
            mat.EnableKeyword("_ALPHATEST_ON");
            mat.renderQueue = 2450;
        }
        
        Texture2D loaded = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Block/TextureAtlas.png");
        if(mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", loaded);
        if(mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", loaded);
        
        EditorUtility.SetDirty(mat);
        AssetDatabase.SaveAssets();
        
        var wg = GameObject.FindAnyObjectByType<WorldGenerator>();
        if(wg != null) {
            wg.material = mat;
            EditorUtility.SetDirty(wg);
        }
        
        Debug.Log("TEXTURES FIXED SUCCESSFULLY!");
    }
}
