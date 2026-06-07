using UnityEngine;

public static class VoxelData
{
    public static readonly int ChunkWidth = 32;
    public static readonly int ChunkHeight = 320;

    public static readonly int TextureAtlasSizeInBlocks = 16;
    public static float NormalizedBlockTextureSize => 1f / (float)TextureAtlasSizeInBlocks;

    // The 8 vertices of a cube
    public static readonly Vector3[] voxelVerts = new Vector3[8]
    {
        new Vector3(0.0f, 0.0f, 0.0f),
        new Vector3(1.0f, 0.0f, 0.0f),
        new Vector3(1.0f, 1.0f, 0.0f),
        new Vector3(0.0f, 1.0f, 0.0f),
        new Vector3(0.0f, 0.0f, 1.0f),
        new Vector3(1.0f, 0.0f, 1.0f),
        new Vector3(1.0f, 1.0f, 1.0f),
        new Vector3(0.0f, 1.0f, 1.0f),
    };

    // The 6 faces of a cube (Back, Front, Top, Bottom, Left, Right)
    public static readonly Vector3Int[] faceChecks = new Vector3Int[6]
    {
        new Vector3Int(0, 0, -1),
        new Vector3Int(0, 0, 1),
        new Vector3Int(0, 1, 0),
        new Vector3Int(0, -1, 0),
        new Vector3Int(-1, 0, 0),
        new Vector3Int(1, 0, 0)
    };

    // Which vertices make up which face
    public static readonly int[,] voxelTris = new int[6, 4]
    {
        {0, 3, 1, 2}, // Back Face
        {5, 6, 4, 7}, // Front Face
        {3, 7, 2, 6}, // Top Face
        {1, 5, 0, 4}, // Bottom Face
        {4, 7, 0, 3}, // Left Face
        {1, 2, 5, 6}  // Right Face
    };

    // Vertices for asterisk meshes (ultra-dense leaves), extending outwards for a bushy look
    public static readonly Vector3[] crossVerts = new Vector3[16]
    {
        // Plane 1: Diagonal (Bottom-Back-Left to Top-Front-Right)
        new Vector3(-0.15f, -0.15f, -0.15f), // 0
        new Vector3(1.15f, -0.15f, 1.15f),   // 1
        new Vector3(1.15f, 1.15f, 1.15f),    // 2
        new Vector3(-0.15f, 1.15f, -0.15f),  // 3

        // Plane 2: Diagonal (Bottom-Front-Right to Top-Back-Left)
        new Vector3(1.15f, -0.15f, -0.15f),  // 4
        new Vector3(-0.15f, -0.15f, 1.15f),  // 5
        new Vector3(-0.15f, 1.15f, 1.15f),   // 6
        new Vector3(1.15f, 1.15f, -0.15f),   // 7

        // Plane 3: Tilted Forward
        new Vector3(-0.15f, -0.15f, 1.15f),  // 8
        new Vector3(1.15f, -0.15f, 1.15f),   // 9
        new Vector3(1.15f, 1.15f, -0.15f),   // 10
        new Vector3(-0.15f, 1.15f, -0.15f),  // 11

        // Plane 4: Tilted Backward
        new Vector3(-0.15f, -0.15f, -0.15f), // 12
        new Vector3(1.15f, -0.15f, -0.15f),  // 13
        new Vector3(1.15f, 1.15f, 1.15f),    // 14
        new Vector3(-0.15f, 1.15f, 1.15f)    // 15
    };

    public static readonly int[,] crossTris = new int[8, 4]
    {
        {0, 3, 1, 2},   // Plane 1 front
        {1, 2, 0, 3},   // Plane 1 back
        {4, 7, 5, 6},   // Plane 2 front
        {5, 6, 4, 7},   // Plane 2 back
        {8, 11, 9, 10}, // Plane 3 front
        {9, 10, 8, 11}, // Plane 3 back
        {12, 15, 13, 14}, // Plane 4 front
        {13, 14, 12, 15}  // Plane 4 back
    };

    public static readonly Vector2[] voxelUvs = new Vector2[4]
    {
        new Vector2(0.0f, 0.0f),
        new Vector2(0.0f, 1.0f),
        new Vector2(1.0f, 0.0f),
        new Vector2(1.0f, 1.0f)
    };
}
