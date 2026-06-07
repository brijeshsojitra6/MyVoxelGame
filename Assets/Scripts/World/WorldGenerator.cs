using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class WorldGenerator : MonoBehaviour
{
    public Material material;
    public Material waterMaterial;  // Separate animated water material
    public BlockDatabase blockDatabase;
    public BiomeGenerator biomeGenerator;

    public Transform player;
    public int viewDistanceInChunks = 6;

    private Dictionary<Vector3Int, ChunkGenerator> chunks = new Dictionary<Vector3Int, ChunkGenerator>();
    private Vector3Int currentPlayerChunk = Vector3Int.zero;
    
    private Queue<Vector3Int> chunkGenerationQueue = new Queue<Vector3Int>();
    private bool isGeneratingChunks = false;

    void Start()
    {
        biomeGenerator = new BiomeGenerator();

        // Random spawn — pick a random position on dry land across any biome
        if (player != null)
        {
            Vector2Int spawnPos = FindRandomSpawnPosition();
            player.position = new Vector3(spawnPos.x + 0.5f, 300f, spawnPos.y + 0.5f);
        }

        GenerateWorld();

        // Snap player to surface so they always spawn on ground
        if (player != null)
        {
            int x = Mathf.FloorToInt(player.position.x);
            int z = Mathf.FloorToInt(player.position.z);
            int surfaceY = biomeGenerator.GetTerrainHeight(x, z);
            
            // +3 to ensure they don't clip into the floor block
            player.position = new Vector3(player.position.x, surfaceY + 3f, player.position.z);

            // Attach Atmosphere to Player Camera
            Camera cam = player.GetComponentInChildren<Camera>();
            if (cam == null) cam = Camera.main;
            
            if (cam != null && cam.gameObject.GetComponent<WorldAtmosphere>() == null)
            {
                cam.gameObject.AddComponent<WorldAtmosphere>();
            }
        }
    }

    void Update()
    {
        if (player != null)
        {
            Vector3Int playerChunk = new Vector3Int(
                Mathf.FloorToInt(player.position.x / VoxelData.ChunkWidth) * VoxelData.ChunkWidth,
                0,
                Mathf.FloorToInt(player.position.z / VoxelData.ChunkWidth) * VoxelData.ChunkWidth
            );

            if (playerChunk != currentPlayerChunk)
            {
                currentPlayerChunk = playerChunk;
                CheckViewDistance();
            }
        }
    }

    /// <summary>
    /// Finds a random spawn position on dry land (above sea level) across any biome.
    /// Searches within ±2000 blocks from origin.
    /// </summary>
    Vector2Int FindRandomSpawnPosition()
    {
        int range = 2000;
        int seaLevel = biomeGenerator.seaLevel;

        for (int attempt = 0; attempt < 100; attempt++)
        {
            int rx = Random.Range(-range, range);
            int rz = Random.Range(-range, range);
            int height = biomeGenerator.GetTerrainHeight(rx, rz);

            // Must be above sea level (on dry land, not underwater)
            if (height > seaLevel + 1)
                return new Vector2Int(rx, rz);
        }

        // Fallback: search near origin for safe spot
        for (int r = 0; r < 500; r += 10)
        {
            for (int angle = 0; angle < 360; angle += 30)
            {
                int rx = Mathf.FloorToInt(Mathf.Cos(angle * Mathf.Deg2Rad) * r);
                int rz = Mathf.FloorToInt(Mathf.Sin(angle * Mathf.Deg2Rad) * r);
                int height = biomeGenerator.GetTerrainHeight(rx, rz);
                if (height > seaLevel + 1)
                    return new Vector2Int(rx, rz);
            }
        }

        return Vector2Int.zero;
    }

    void GenerateWorld()
    {
        // Generate chunks centered on player position (not always origin)
        Vector3Int center = Vector3Int.zero;
        if (player != null)
        {
            center = new Vector3Int(
                Mathf.FloorToInt(player.position.x / VoxelData.ChunkWidth) * VoxelData.ChunkWidth,
                0,
                Mathf.FloorToInt(player.position.z / VoxelData.ChunkWidth) * VoxelData.ChunkWidth
            );
        }

        // 1. Generate the chunk right under the player IMMEDIATELY so they don't fall
        CreateChunk(center);
        currentPlayerChunk = center;

        // 2. Queue the rest of the surrounding chunks to generate asynchronously
        CheckViewDistance();
    }

    void CheckViewDistance()
    {
        for (int x = -viewDistanceInChunks; x <= viewDistanceInChunks; x++)
        {
            for (int z = -viewDistanceInChunks; z <= viewDistanceInChunks; z++)
            {
                Vector3Int chunkPos = new Vector3Int(
                    currentPlayerChunk.x + (x * VoxelData.ChunkWidth), 
                    0, 
                    currentPlayerChunk.z + (z * VoxelData.ChunkWidth)
                );

                if (!chunks.ContainsKey(chunkPos) && !chunkGenerationQueue.Contains(chunkPos))
                {
                    chunkGenerationQueue.Enqueue(chunkPos);
                }
            }
        }

        // Start the Coroutine if it's not already running
        if (!isGeneratingChunks && chunkGenerationQueue.Count > 0)
        {
            StartCoroutine(GenerateChunksCoroutine());
        }

        // Unload distant chunks for performance
        List<Vector3Int> chunksToRemove = new List<Vector3Int>();
        foreach (var chunk in chunks)
        {
            float dist = Vector3Int.Distance(chunk.Key, currentPlayerChunk);
            if (dist > (viewDistanceInChunks + 2) * VoxelData.ChunkWidth)
            {
                chunksToRemove.Add(chunk.Key);
            }
        }
        foreach (var key in chunksToRemove)
        {
            Destroy(chunks[key].gameObject);
            chunks.Remove(key);
        }
    }

    IEnumerator GenerateChunksCoroutine()
    {
        isGeneratingChunks = true;
        
        while (chunkGenerationQueue.Count > 0)
        {
            float startTime = Time.realtimeSinceStartup;

            while (chunkGenerationQueue.Count > 0 && (Time.realtimeSinceStartup - startTime) < 0.008f)
            {
                Vector3Int chunkPos = chunkGenerationQueue.Dequeue();
                
                if (!chunks.ContainsKey(chunkPos))
                {
                    CreateChunk(chunkPos);
                }
            }

            yield return null; // Wait for the next frame
        }
        
        isGeneratingChunks = false;
    }

    void CreateChunk(Vector3Int position)
    {
        GameObject newChunkObject = new GameObject("Chunk_" + position.x + "_" + position.z);
        newChunkObject.transform.SetParent(this.transform);

        ChunkGenerator chunk = newChunkObject.AddComponent<ChunkGenerator>();
        newChunkObject.GetComponent<MeshRenderer>().material = material;
        
        chunk.Initialize(this, position);
        
        chunks.Add(position, chunk);
    }

    /// <summary>
    /// Returns block ID at any world position (used for cross-chunk boundary checks).
    /// </summary>
    public byte GetBlock(int x, int y, int z)
    {
        if (y >= VoxelData.ChunkHeight || y < 0) return (byte)BlockID.Air;
        return biomeGenerator.GetBlockAtPosition(x, y, z);
    }
}
