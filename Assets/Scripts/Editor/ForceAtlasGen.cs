using UnityEngine;
using UnityEditor;
using System.IO;

public class ForceAtlasGen {
    [MenuItem("Hytara/Force Generate Atlas")]
    public static void Gen() {
        try {
            string[] textureNames = {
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

            Texture2D firstTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Block/" + textureNames[0]);
            if (firstTex == null) {
                File.WriteAllText("atlas_log.txt", "First tex is null");
                return;
            }

            int tileSize = firstTex.width;
            int atlasSize = tileSize * 16;
            Texture2D atlas = new Texture2D(atlasSize, atlasSize, TextureFormat.RGBA32, false);
            
            Color32[] clearColors = new Color32[atlasSize * atlasSize];
            atlas.SetPixels32(clearColors);

            string logStr = "Start Gen\n";
            for (int i = 0; i < textureNames.Length; i++) {
                string p = "Assets/Art/Block/" + textureNames[i];
                TextureImporter imp = (TextureImporter)AssetImporter.GetAtPath(p);
                if (imp != null && !imp.isReadable) {
                    imp.isReadable = true;
                    imp.SaveAndReimport();
                }
                Texture2D t = AssetDatabase.LoadAssetAtPath<Texture2D>(p);
                if (t != null) {
                    int x = (i % 16) * tileSize;
                    int y = (15 - (i / 16)) * tileSize;
                    logStr += $"Loaded {textureNames[i]} size {t.width}x{t.height}\n";
                    try {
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
                            logStr += $"  -> Resized and SetPixels success\n";
                        } else {
                            atlas.SetPixels(x, y, tileSize, tileSize, t.GetPixels());
                            logStr += $"  -> SetPixels success\n";
                        }
                    } catch (System.Exception ex) {
                        logStr += $"  -> ERROR: {ex.Message}\n";
                    }
                } else {
                    logStr += $"Failed to load: {textureNames[i]}\n";
                }
            }
            atlas.Apply();
            byte[] bytes = atlas.EncodeToPNG();
            File.WriteAllBytes(Application.dataPath + "/Art/Block/TextureAtlas.png", bytes);
            
            AssetDatabase.ImportAsset("Assets/Art/Block/TextureAtlas.png", ImportAssetOptions.ForceUpdate);
            
            Material mat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Block/VoxelMaterial.mat");
            if (mat == null) {
                mat = new Material(Shader.Find("Standard"));
                AssetDatabase.CreateAsset(mat, "Assets/Art/Block/VoxelMaterial.mat");
            }
            
            bool isURP = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline != null;
            mat.shader = isURP ? Shader.Find("Universal Render Pipeline/Lit") : Shader.Find("Standard");
            
            Texture2D loaded = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Block/TextureAtlas.png");
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", loaded);
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", loaded);
            
            EditorUtility.SetDirty(mat);
            AssetDatabase.SaveAssets();
            File.WriteAllText("atlas_log.txt", logStr + "SUCCESS");
        } catch(System.Exception e) {
            File.WriteAllText("atlas_log.txt", "FATAL ERROR: " + e.ToString());
        }
    }
}
// Trigger recompile
