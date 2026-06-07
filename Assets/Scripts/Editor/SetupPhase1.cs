using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.InputSystem;

public class SetupPhase1
{
    [MenuItem("Hytara/Run Phase 1 Setup")]
    public static void RunSetup()
    {
        // 1. Create Texture Atlas and Material
        CreateMaterialAndAtlas();

        // 2. Create BlockDatabase
        CreateBlockDatabase();

        // 3. Setup Scene
        SetupScene();

        Debug.Log("Phase 1 Setup Complete! Please click Play.");
    }

    private static void CreateBlockDatabase()
    {
        string path = "Assets/Settings/BlockDatabase.asset";
        BlockDatabase database = AssetDatabase.LoadAssetAtPath<BlockDatabase>(path);
        
        // Always recreate to ensure block IDs match the current enum
        if (database != null)
        {
            AssetDatabase.DeleteAsset(path);
        }
        {
            database = ScriptableObject.CreateInstance<BlockDatabase>();

            // Creating block types - Array index MUST match BlockID enum value
            // Texture IDs map to position in the Texture Atlas
            database.blocks = new BlockType[]
            {
                // ID 0: Air
                new BlockType { id = BlockID.Air, blockName = "Air", isSolid = false, isTransparent = true },
                // ID 1: Bedrock
                new BlockType { id = BlockID.Bedrock, blockName = "Bedrock", isSolid = true, 
                    backFaceTexture=9, frontFaceTexture=9, topFaceTexture=9, bottomFaceTexture=9, leftFaceTexture=9, rightFaceTexture=9 },
                // ID 2: Clay (using Dirt texture as placeholder)
                new BlockType { id = BlockID.Clay, blockName = "Clay", isSolid = true, 
                    backFaceTexture=1, frontFaceTexture=1, topFaceTexture=1, bottomFaceTexture=1, leftFaceTexture=1, rightFaceTexture=1 },
                // ID 3: Dirt
                new BlockType { id = BlockID.Dirt, blockName = "Dirt", isSolid = true, 
                    backFaceTexture=1, frontFaceTexture=1, topFaceTexture=1, bottomFaceTexture=1, leftFaceTexture=1, rightFaceTexture=1 },
                // ID 4: Grass (Top=green, Sides=grass_side, Bottom=dirt)
                new BlockType { id = BlockID.Grass, blockName = "Grass", isSolid = true, 
                    backFaceTexture=2, frontFaceTexture=2, topFaceTexture=3, bottomFaceTexture=8, leftFaceTexture=2, rightFaceTexture=2 },
                // ID 5: Water
                new BlockType { id = BlockID.Water, blockName = "Water", isSolid = false, isTransparent = true,
                    backFaceTexture=6, frontFaceTexture=6, topFaceTexture=6, bottomFaceTexture=6, leftFaceTexture=6, rightFaceTexture=6 },
                // ID 6: Lava
                new BlockType { id = BlockID.Lava, blockName = "Lava", isSolid = false, isTransparent = true,
                    backFaceTexture=10, frontFaceTexture=10, topFaceTexture=10, bottomFaceTexture=10, leftFaceTexture=10, rightFaceTexture=10 },
                // ID 7: Gravel (using Stone texture as placeholder)
                new BlockType { id = BlockID.Gravel, blockName = "Gravel", isSolid = true, 
                    backFaceTexture=0, frontFaceTexture=0, topFaceTexture=0, bottomFaceTexture=0, leftFaceTexture=0, rightFaceTexture=0 },
                // ID 8: Stone
                new BlockType { id = BlockID.Stone, blockName = "Stone", isSolid = true, 
                    backFaceTexture=0, frontFaceTexture=0, topFaceTexture=7, bottomFaceTexture=0, leftFaceTexture=0, rightFaceTexture=0 },
                // ID 9: Deepstone (using dark stone texture as placeholder)
                new BlockType { id = BlockID.Deepstone, blockName = "Deepstone", isSolid = true, 
                    backFaceTexture=0, frontFaceTexture=0, topFaceTexture=0, bottomFaceTexture=0, leftFaceTexture=0, rightFaceTexture=0 },
                // ID 10: Magma Stone (using Lava texture)
                new BlockType { id = BlockID.MagmaStone, blockName = "Magma Stone", isSolid = true, 
                    backFaceTexture=10, frontFaceTexture=10, topFaceTexture=10, bottomFaceTexture=10, leftFaceTexture=10, rightFaceTexture=10 },
                // ID 11: Sand
                new BlockType { id = BlockID.Sand, blockName = "Sand", isSolid = true, 
                    backFaceTexture=4, frontFaceTexture=4, topFaceTexture=4, bottomFaceTexture=4, leftFaceTexture=4, rightFaceTexture=4 },
                // ID 12: Sandstone
                new BlockType { id = BlockID.Sandstone, blockName = "Sandstone", isSolid = true, 
                    backFaceTexture=5, frontFaceTexture=5, topFaceTexture=5, bottomFaceTexture=5, leftFaceTexture=5, rightFaceTexture=5 }
            };

            if (!AssetDatabase.IsValidFolder("Assets/Settings"))
                AssetDatabase.CreateFolder("Assets", "Settings");

            AssetDatabase.CreateAsset(database, path);
            AssetDatabase.SaveAssets();
            Debug.Log("Created BlockDatabase at " + path);
        }
    }

    private static void SetupScene()
    {
        // Get or Create WorldGenerator
        WorldGenerator worldGen = GameObject.FindAnyObjectByType<WorldGenerator>();
        if (worldGen == null)
        {
            GameObject wgObj = new GameObject("WorldGenerator");
            worldGen = wgObj.AddComponent<WorldGenerator>();
            wgObj.transform.position = Vector3.zero;
        }

        // Assign Material and BlockDatabase
        Material voxelMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Block/VoxelMaterial.mat");
        if (voxelMat == null)
        {
            Debug.LogError("VoxelMaterial not found! Trying to find it...");
            // fallback
            voxelMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        }
        BlockDatabase blockDb = AssetDatabase.LoadAssetAtPath<BlockDatabase>("Assets/Settings/BlockDatabase.asset");

        worldGen.material = voxelMat;
        
        Material waterMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Block/WaterMaterial.mat");
        if (waterMat == null)
        {
            waterMat = new Material(Shader.Find("Hytara/WaterShader"));
            AssetDatabase.CreateAsset(waterMat, "Assets/Art/Block/WaterMaterial.mat");
        }
        worldGen.waterMaterial = waterMat;

        worldGen.blockDatabase = blockDb;

        // Find or Create Player
        PlayerController playerController = GameObject.FindAnyObjectByType<PlayerController>();
        GameObject playerObj = null;

        if (playerController == null)
        {
            playerObj = new GameObject("Player");
            playerObj.transform.position = new Vector3(0, 300, 0); // Spawn above new mountains
            playerController = playerObj.AddComponent<PlayerController>();
            
            CharacterController cc = playerObj.GetComponent<CharacterController>();
            cc.radius = 0.4f;
            cc.height = 1.8f;
            cc.center = new Vector3(0, 0.9f, 0);
        }
        else
        {
            playerObj = playerController.gameObject;
        }

        worldGen.player = playerObj.transform;

        // Attach Main Camera to Player
        Camera mainCam = Camera.main;
        if (mainCam != null && mainCam.transform.parent != playerObj.transform)
        {
            mainCam.transform.SetParent(playerObj.transform);
            mainCam.transform.localPosition = new Vector3(0, 1.6f, 0); // Eye level
            mainCam.transform.localRotation = Quaternion.identity;
        }

        // Setup Input Actions
        InputActionAsset inputAsset = AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/InputSystem_Actions.inputactions");
        if (inputAsset != null)
        {
            InputActionMap playerMap = inputAsset.FindActionMap("Player");
            if (playerMap != null)
            {
                playerController.moveAction = InputActionReference.Create(playerMap.FindAction("Move"));
                playerController.lookAction = InputActionReference.Create(playerMap.FindAction("Look"));
                playerController.jumpAction = InputActionReference.Create(playerMap.FindAction("Jump"));
                playerController.sprintAction = InputActionReference.Create(playerMap.FindAction("Sprint"));
            }
        }

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("Scene setup completed.");
    }

    private static void CreateMaterialAndAtlas()
    {
        string materialPath = "Assets/Art/Block/VoxelMaterial.mat";
        
        string[] textureNames = {
            "Cobble_stone_block.png", // 0
            "Dirt.png",              // 1
            "Grass_block_side.png",  // 2
            "Grass_block_top.png",   // 3
            "Sand.png",              // 4
            "Sandstone.png",         // 5
            "Water.png",             // 6
            "Cobble_stone_block_Top.png", // 7
            "Grass_block_bottom.png", // 8
            "Red_Bedrock_block.png",  // 9
            "Lava.png"                // 10
        };

        Texture2D firstTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Block/" + textureNames[0]);
        if (firstTex == null) { Debug.LogWarning("Textures not found. Atlas generation skipped."); return; }
        
        int tileSize = firstTex.width;
        int atlasSize = tileSize * 16;
        Texture2D atlas = new Texture2D(atlasSize, atlasSize, TextureFormat.RGBA32, false);
        
        Color32[] clearColors = new Color32[atlasSize * atlasSize];
        atlas.SetPixels32(clearColors);

        for (int i = 0; i < textureNames.Length; i++)
        {
            string texPath = "Assets/Art/Block/" + textureNames[i];
            
            // Ensure texture is readable before GetPixels
            TextureImporter texImp = (TextureImporter)AssetImporter.GetAtPath(texPath);
            if (texImp != null && !texImp.isReadable)
            {
                texImp.isReadable = true;
                texImp.SaveAndReimport();
            }

            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            if (tex != null)
            {
                int xIndex = i % 16;
                int yIndex = i / 16;
                int xPixel = xIndex * tileSize;
                int yPixel = (15 - yIndex) * tileSize;

                atlas.SetPixels(xPixel, yPixel, tileSize, tileSize, tex.GetPixels());
            }
        }
        atlas.Apply();

        byte[] bytes = atlas.EncodeToPNG();
        System.IO.File.WriteAllBytes(Application.dataPath + "/Art/Block/TextureAtlas.png", bytes);
        
        // Force synchronous import so it's immediately available to load
        AssetDatabase.ImportAsset("Assets/Art/Block/TextureAtlas.png", ImportAssetOptions.ForceUpdate);

        Texture2D loadedAtlas = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Block/TextureAtlas.png");
        if (loadedAtlas != null)
        {
            TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath("Assets/Art/Block/TextureAtlas.png");
            if (importer != null)
            {
                importer.filterMode = FilterMode.Point;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }
        }

        Material mat = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        if (mat == null)
        {
            mat = new Material(Shader.Find("Standard"));
            AssetDatabase.CreateAsset(mat, materialPath);
        }

        // Detect if URP is active
        bool isURP = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline != null;
        Shader targetShader = isURP ? Shader.Find("Universal Render Pipeline/Lit") : Shader.Find("Standard");
        
        if (targetShader != null)
        {
            mat.shader = targetShader;
        }

        // URP Lit uses _BaseMap, Standard uses _MainTex
        if (mat.HasProperty("_BaseMap"))
            mat.SetTexture("_BaseMap", loadedAtlas);
        if (mat.HasProperty("_MainTex"))
            mat.SetTexture("_MainTex", loadedAtlas);

        EditorUtility.SetDirty(mat);

        // Also update water material with dedicated water textures
        Material waterMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Block/WaterMaterial.mat");
        if (waterMat != null)
        {
            // Load and assign the three water textures
            string[] waterTexPaths = {
                "Assets/Art/Block/water_still.png",
                "Assets/Art/Block/water_flow.png",
                "Assets/Art/Block/water_overlay.png"
            };
            string[] waterTexProps = { "_StillTex", "_FlowTex", "_OverlayTex" };

            for (int w = 0; w < waterTexPaths.Length; w++)
            {
                // Ensure readable + point filtering
                TextureImporter wImp = (TextureImporter)AssetImporter.GetAtPath(waterTexPaths[w]);
                if (wImp != null)
                {
                    bool needsReimport = false;
                    if (!wImp.isReadable) { wImp.isReadable = true; needsReimport = true; }
                    if (wImp.filterMode != FilterMode.Point) { wImp.filterMode = FilterMode.Point; needsReimport = true; }
                    if (wImp.textureCompression != TextureImporterCompression.Uncompressed) 
                    { wImp.textureCompression = TextureImporterCompression.Uncompressed; needsReimport = true; }
                    // Ensure full alpha channel is preserved
                    if (wImp.alphaSource != TextureImporterAlphaSource.FromInput)
                    { wImp.alphaSource = TextureImporterAlphaSource.FromInput; needsReimport = true; }
                    if (needsReimport) wImp.SaveAndReimport();
                }

                Texture2D waterTex = AssetDatabase.LoadAssetAtPath<Texture2D>(waterTexPaths[w]);
                if (waterTex != null && waterMat.HasProperty(waterTexProps[w]))
                {
                    waterMat.SetTexture(waterTexProps[w], waterTex);
                }
            }

            EditorUtility.SetDirty(waterMat);
        }

        AssetDatabase.SaveAssets();
        Debug.Log("Created/Updated Texture Atlas, VoxelMaterial, and WaterMaterial.");
    }
}
