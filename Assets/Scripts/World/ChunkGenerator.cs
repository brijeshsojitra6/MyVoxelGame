using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(MeshFilter))]
[RequireComponent(typeof(MeshRenderer))]
[RequireComponent(typeof(MeshCollider))]
public class ChunkGenerator : MonoBehaviour
{
    public byte[,,] voxelMap;
    
    // Solid mesh data (has collider — player walks on these)
    private List<Vector3> solidVertices = new List<Vector3>(8192);
    private List<int> solidTriangles = new List<int>(12288);
    private List<Vector2> solidUvs = new List<Vector2>(8192);
    private List<Color> solidColors = new List<Color>(8192);
    private int solidVertexIndex = 0;

    // Liquid mesh data (NO collider — player falls through these)
    private List<Vector3> liquidVertices = new List<Vector3>(1024);
    private List<int> liquidTriangles = new List<int>(2048);
    private List<Vector2> liquidUvs = new List<Vector2>(1024);
    private int liquidVertexIndex = 0;
    
    public Vector3Int position;
    
    private WorldGenerator world;
    private MeshFilter meshFilter;
    private MeshCollider meshCollider;
    
    // Child object for liquid rendering
    private GameObject liquidObject;

    public void Initialize(WorldGenerator _world, Vector3Int _position)
    {
        world = _world;
        position = _position;
        transform.position = position;

        meshFilter = GetComponent<MeshFilter>();
        meshCollider = GetComponent<MeshCollider>();
        
        voxelMap = new byte[VoxelData.ChunkWidth, VoxelData.ChunkHeight, VoxelData.ChunkWidth];

        PopulateVoxelMap();
        
        // Spawn trees into voxelMap before generating the mesh
        TreeSpawner spawner = world.GetComponent<TreeSpawner>();
        if (spawner != null)
        {
            ChunkTreeGenerator.GenerateTrees(this, spawner, world);
        }

        CreateMeshData();
        CreateMeshes();
    }

    /// <summary>
    /// Column-optimized voxel generation.
    /// </summary>
    void PopulateVoxelMap()
    {
        for (int x = 0; x < VoxelData.ChunkWidth; x++)
        {
            for (int z = 0; z < VoxelData.ChunkWidth; z++)
            {
                int globalX = x + position.x;
                int globalZ = z + position.z;

                BiomeGenerator.ColumnData col = world.biomeGenerator.GetColumnData(globalX, globalZ);

                for (int y = 0; y < VoxelData.ChunkHeight; y++)
                {
                    voxelMap[x, y, z] = world.biomeGenerator.GetBlockAtY(col, y);
                }
            }
        }
    }

    void CreateMeshData()
    {
        for (int y = 0; y < VoxelData.ChunkHeight; y++)
        {
            for (int x = 0; x < VoxelData.ChunkWidth; x++)
            {
                for (int z = 0; z < VoxelData.ChunkWidth; z++)
                {
                    if (voxelMap[x, y, z] != (byte)BlockID.Air)
                        AddVoxelDataToChunk(new Vector3(x, y, z));
                }
            }
        }
    }

    /// <summary>
    /// Smart face culling for both solid and transparent blocks.
    /// </summary>
    bool CheckVoxel(int x, int y, int z, byte currentBlockID)
    {
        if (world == null || world.blockDatabase == null) 
            return true;

        byte neighborID;

        if (x < 0 || x > VoxelData.ChunkWidth - 1 || y < 0 || y > VoxelData.ChunkHeight - 1 || z < 0 || z > VoxelData.ChunkWidth - 1)
        {
            neighborID = world.GetBlock(x + position.x, y + position.y, z + position.z);
        }
        else
        {
            neighborID = voxelMap[x, y, z];
        }

        BlockType neighborType = world.blockDatabase.GetBlockType(neighborID);
        BlockType currentType = world.blockDatabase.GetBlockType(currentBlockID);

        // Leaves (cross mesh blocks) have transparent cutouts, so you can see through them.
        // Therefore, they should NEVER cull the faces of adjacent blocks!
        if (neighborType.isCrossMesh) return false;

        // Solid neighbor always hides the face
        if (neighborType.isSolid) return true;

        // Transparent block next to same type = hide internal faces only for liquids
        if (currentType.isTransparent && !currentType.isSolid && neighborID == currentBlockID) return true;

        return false;
    }

    void AddVoxelDataToChunk(Vector3 pos)
    {
        byte blockID = voxelMap[(int)pos.x, (int)pos.y, (int)pos.z];
        BlockType type = world.blockDatabase.GetBlockType(blockID);

        // Hytale leaves are pure custom models (Asterisk mesh). They have NO solid inner cube!
        if (type.isCrossMesh)
        {
            AddCrossMeshData(pos, type, blockID);
            return; 
        }

        bool isLiquid = type.isTransparent && !type.isSolid; // Water, Lava

        int posX = (int)pos.x;
        int posY = (int)pos.y;
        int posZ = (int)pos.z;

        for (int p = 0; p < 6; p++)
        {
            int checkX = posX + (int)VoxelData.faceChecks[p].x;
            int checkY = posY + (int)VoxelData.faceChecks[p].y;
            int checkZ = posZ + (int)VoxelData.faceChecks[p].z;

            if (!CheckVoxel(checkX, checkY, checkZ, blockID))
            {
                int textureID = type.GetTextureID(p);

                if (isLiquid)
                {
                    // Liquid uses its own textures (not the atlas), so use simple tiling UVs
                    liquidUvs.Add(new Vector2(0, 0));
                    liquidUvs.Add(new Vector2(0, 1));
                    liquidUvs.Add(new Vector2(1, 0));
                    liquidUvs.Add(new Vector2(1, 1));

                    for (int i = 0; i < 4; i++)
                    {
                        Vector3 vert = pos + VoxelData.voxelVerts[VoxelData.voxelTris[p, i]];
                        liquidVertices.Add(vert);
                    }

                    liquidTriangles.Add(liquidVertexIndex);
                    liquidTriangles.Add(liquidVertexIndex + 1);
                    liquidTriangles.Add(liquidVertexIndex + 2);
                    liquidTriangles.Add(liquidVertexIndex + 2);
                    liquidTriangles.Add(liquidVertexIndex + 1);
                    liquidTriangles.Add(liquidVertexIndex + 3);

                    liquidVertexIndex += 4;
                }
                else
                {
                    bool unused = AddTexture(textureID, solidUvs, pos, p, blockID);

                    solidVertices.Add(pos + VoxelData.voxelVerts[VoxelData.voxelTris[p, 0]]);
                    solidVertices.Add(pos + VoxelData.voxelVerts[VoxelData.voxelTris[p, 1]]);
                    solidVertices.Add(pos + VoxelData.voxelVerts[VoxelData.voxelTris[p, 2]]);
                    solidVertices.Add(pos + VoxelData.voxelVerts[VoxelData.voxelTris[p, 3]]);

                    solidColors.Add(Color.black);
                    solidColors.Add(Color.black);
                    solidColors.Add(Color.black);
                    solidColors.Add(Color.black);

                    solidTriangles.Add(solidVertexIndex);
                    solidTriangles.Add(solidVertexIndex + 1);
                    solidTriangles.Add(solidVertexIndex + 2);
                    solidTriangles.Add(solidVertexIndex + 2);
                    solidTriangles.Add(solidVertexIndex + 1);
                    solidTriangles.Add(solidVertexIndex + 3);

                    solidVertexIndex += 4;
                }
            }
        }
    }

    void AddCrossMeshData(Vector3 pos, BlockType type, byte blockID)
    {
        int textureID = type.GetTextureID(0); // Cross mesh uses a single texture
        int numQuads = VoxelData.crossTris.GetLength(0);

        // Calculate "YawPitchRollStep1" random rotation (steps of 90 degrees) for the "Ball" custom model
        int posX = Mathf.FloorToInt(pos.x + transform.position.x);
        int posY = Mathf.FloorToInt(pos.y + transform.position.y);
        int posZ = Mathf.FloorToInt(pos.z + transform.position.z);
        int hash = Mathf.Abs(posX * 73856093 ^ posY * 19349663 ^ posZ * 83492791);
        
        int rotX = (hash % 4) * 90;
        int rotY = ((hash / 4) % 4) * 90;
        int rotZ = ((hash / 16) % 4) * 90;
        Quaternion rotation = Quaternion.Euler(rotX, rotY, rotZ);
        Vector3 center = new Vector3(0.5f, 0.5f, 0.5f);

        // UV calculation
        float y = textureID / VoxelData.TextureAtlasSizeInBlocks;
        float x = textureID - (y * VoxelData.TextureAtlasSizeInBlocks);
        x *= VoxelData.NormalizedBlockTextureSize;
        y *= VoxelData.NormalizedBlockTextureSize;
        y = 1f - y - VoxelData.NormalizedBlockTextureSize;

        Vector2 uv0 = new Vector2(x, y);
        Vector2 uv1 = new Vector2(x, y + VoxelData.NormalizedBlockTextureSize);
        Vector2 uv2 = new Vector2(x + VoxelData.NormalizedBlockTextureSize, y);
        Vector2 uv3 = new Vector2(x + VoxelData.NormalizedBlockTextureSize, y + VoxelData.NormalizedBlockTextureSize);

        for (int p = 0; p < numQuads; p++)
        {
            solidUvs.Add(uv0);
            solidUvs.Add(uv1);
            solidUvs.Add(uv2);
            solidUvs.Add(uv3);

            for (int i = 0; i < 4; i++)
            {
                Vector3 vert = VoxelData.crossVerts[VoxelData.crossTris[p, i]];
                vert = rotation * (vert - center) + center;
                solidVertices.Add(pos + vert);
                solidColors.Add(Color.red);
            }
            solidTriangles.Add(solidVertexIndex);
            solidTriangles.Add(solidVertexIndex + 1);
            solidTriangles.Add(solidVertexIndex + 2);
            solidTriangles.Add(solidVertexIndex + 2);
            solidTriangles.Add(solidVertexIndex + 1);
            solidTriangles.Add(solidVertexIndex + 3);

            solidVertexIndex += 4;
        }
    }

    bool AddTexture(int textureID, List<Vector2> targetUvs, Vector3 pos, int faceIndex, byte blockID)
    {
        float y = textureID / VoxelData.TextureAtlasSizeInBlocks;
        float x = textureID - (y * VoxelData.TextureAtlasSizeInBlocks);

        x *= VoxelData.NormalizedBlockTextureSize;
        y *= VoxelData.NormalizedBlockTextureSize;

        y = 1f - y - VoxelData.NormalizedBlockTextureSize;

        Vector2 uv0 = new Vector2(x, y);
        Vector2 uv1 = new Vector2(x, y + VoxelData.NormalizedBlockTextureSize);
        Vector2 uv2 = new Vector2(x + VoxelData.NormalizedBlockTextureSize, y);
        Vector2 uv3 = new Vector2(x + VoxelData.NormalizedBlockTextureSize, y + VoxelData.NormalizedBlockTextureSize);

        // Randomize UVs to break up texture repetition
        int posX = Mathf.FloorToInt(pos.x + transform.position.x);
        int posY = Mathf.FloorToInt(pos.y + transform.position.y);
        int posZ = Mathf.FloorToInt(pos.z + transform.position.z);
        int hash = Mathf.Abs(posX * 73856093 ^ posY * 19349663 ^ posZ * 83492791 ^ faceIndex * 374761393);
        
        bool canRotateFully = (blockID == (byte)BlockID.Stone || blockID == (byte)BlockID.Dirt || 
                               blockID == (byte)BlockID.Sand || blockID == (byte)BlockID.Sandstone || 
                               blockID == (byte)BlockID.Bedrock || blockID == (byte)BlockID.Deepstone || 
                               blockID == (byte)BlockID.MagmaStone || blockID == (byte)BlockID.Gravel || 
                               blockID == (byte)BlockID.Clay || 
                               (blockID == (byte)BlockID.Grass && (faceIndex == 2 || faceIndex == 3)));

        // We only use 180 degree rotation. 90/270 and flipping cause texture shearing on diagonals 
        // unless triangles are also changed, which caused invisible faces due to winding order issues.
        if (canRotateFully && (hash % 2 == 1))
        {
            // 180 degree rotation (preserves texture diagonals perfectly)
            targetUvs.Add(uv3); 
            targetUvs.Add(uv2); 
            targetUvs.Add(uv1); 
            targetUvs.Add(uv0); 
        }
        else
        {
            // Normal (0 degrees)
            targetUvs.Add(uv0); 
            targetUvs.Add(uv1); 
            targetUvs.Add(uv2); 
            targetUvs.Add(uv3); 
        }

        return false;
    }

    void CreateMeshes()
    {
        // ─── Solid Mesh (with collider) ───
        Mesh solidMesh = new Mesh();
        solidMesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        solidMesh.vertices = solidVertices.ToArray();
        solidMesh.triangles = solidTriangles.ToArray();
        solidMesh.uv = solidUvs.ToArray();
        solidMesh.colors = solidColors.ToArray();
        solidMesh.RecalculateNormals();

        meshFilter.mesh = solidMesh;
        meshCollider.sharedMesh = solidMesh;

        // ─── Liquid Mesh (render only, NO collider) ───
        if (liquidVertices.Count > 0)
        {
            liquidObject = new GameObject("Liquid");
            liquidObject.transform.SetParent(transform);
            liquidObject.transform.localPosition = Vector3.zero;

            MeshFilter lmf = liquidObject.AddComponent<MeshFilter>();
            MeshRenderer lmr = liquidObject.AddComponent<MeshRenderer>();

            // Use water material if available, else fallback to solid material
            if (world.waterMaterial != null)
                lmr.material = world.waterMaterial;
            else
                lmr.material = GetComponent<MeshRenderer>().material;

            Mesh liquidMesh = new Mesh();
            liquidMesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            liquidMesh.vertices = liquidVertices.ToArray();
            liquidMesh.triangles = liquidTriangles.ToArray();
            liquidMesh.uv = liquidUvs.ToArray();
            liquidMesh.RecalculateNormals();

            lmf.mesh = liquidMesh;
            // NO MeshCollider here — player falls right through!
        }
    }
}

public static class ChunkTreeGenerator
{
    /// <summary>
    /// Generates JSON-based trees for this chunk using deterministic randomness.
    /// </summary>
    public static void GenerateTrees(ChunkGenerator chunk, TreeSpawner spawner, WorldGenerator world)
    {
        // If the cache hasn't been initialized (e.g., in Editor scripts or first run), initialize it
        if (spawner.cachedTrees == null || spawner.cachedTrees.Count == 0)
        {
            spawner.InitializeCache();
        }

        if (spawner.cachedTrees.Count == 0)
        {
            Debug.LogWarning("Tree Generator: No cached trees! Did JSON parsing fail?");
            return; // No tree variants loaded
        }

        // Deterministic PRNG seeded by chunk coordinates
        System.Random prng = new System.Random((chunk.position.x * 1000) + chunk.position.z);
        
        List<Vector2Int> treePositions = new List<Vector2Int>();

        int margin = Mathf.CeilToInt(spawner.minSpacing / 2f);

        for (int x = margin; x < VoxelData.ChunkWidth - margin; x++)
        {
            for (int z = margin; z < VoxelData.ChunkWidth - margin; z++)
            {
                // Roll the spawn chance
                if (prng.NextDouble() < spawner.spawnChance)
                {
                    Vector2Int localPos = new Vector2Int(x, z);
                    bool tooClose = false;

                    // Check distance against already spawned trees in this chunk
                    foreach (Vector2Int pos in treePositions)
                    {
                        if (Vector2Int.Distance(localPos, pos) < spawner.minSpacing)
                        {
                            tooClose = true;
                            break;
                        }
                    }

                    if (!tooClose)
                    {
                        int globalX = chunk.position.x + x;
                        int globalZ = chunk.position.z + z;

                        // Find the surface block
                        BiomeGenerator.ColumnData col = world.biomeGenerator.GetColumnData(globalX, globalZ);
                        int terrainHeight = col.terrainHeight;

                        byte surfaceBlockID = world.biomeGenerator.GetBlockAtY(col, terrainHeight);

                        if (surfaceBlockID == (byte)BlockID.Grass)
                        {
                            treePositions.Add(localPos);
                            
                            // Base position for the tree (local to the chunk)
                            Vector3Int localSpawnPos = new Vector3Int(x, terrainHeight + 1, z);
                            
                            // Select a random tree variant
                            int variantIndex = prng.Next(0, spawner.cachedTrees.Count);
                            TreeStructure selectedTree = spawner.cachedTrees[variantIndex];

                            SpawnJsonTree(localSpawnPos, selectedTree, spawner, chunk);
                        }
                    }
                }
            }
        }
    }

    private static void SpawnJsonTree(Vector3Int localBasePosition, TreeStructure treeData, TreeSpawner spawner, ChunkGenerator chunk)
    {
        foreach (TreeBlock block in treeData.blocks)
        {
            BlockID blockID = spawner.GetBlockIDForName(block.name);
            
            if (blockID == BlockID.Air)
            {
                Debug.LogWarning($"Mapping Failed! Block '{block.name}' was not found in Block Mappings. Check exact spelling.");
            }
            else
            {
                int localX = localBasePosition.x + (block.x - treeData.anchorX);
                int localY = (localBasePosition.y - 1) + (block.y - treeData.anchorY);
                int localZ = localBasePosition.z + (block.z - treeData.anchorZ);

                // Make sure the block falls within this chunk's bounds to prevent array out of bounds
                if (localX >= 0 && localX < VoxelData.ChunkWidth &&
                    localY >= 0 && localY < VoxelData.ChunkHeight &&
                    localZ >= 0 && localZ < VoxelData.ChunkWidth)
                {
                    // Only overwrite Air (0) or other replaceable blocks to avoid deleting terrain
                    byte currentBlock = chunk.voxelMap[localX, localY, localZ];
                    if (currentBlock == (byte)BlockID.Air || currentBlock == (byte)BlockID.Water)
                    {
                        chunk.voxelMap[localX, localY, localZ] = (byte)blockID;
                    }
                }
            }
        }
    }
}
