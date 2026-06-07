using System.Collections.Generic;
using UnityEngine;

public enum BlockID : byte
{
    Air = 0,
    Bedrock = 1,
    Clay = 2,
    Dirt = 3,
    Grass = 4,
    Water = 5,
    Lava = 6,
    Gravel = 7,
    Stone = 8,
    Deepstone = 9,
    MagmaStone = 10,
    Sand = 11,
    Sandstone = 12,
    OakWood = 13,
    OakLeaves = 14
}

[System.Serializable]
public class BlockType
{
    public string blockName;
    public BlockID id;
    public bool isSolid = true;
    public bool isTransparent = false;
    public bool isCrossMesh = false;

    [Header("Texture Values (Atlas)")]
    public int backFaceTexture;
    public int frontFaceTexture;
    public int topFaceTexture;
    public int bottomFaceTexture;
    public int leftFaceTexture;
    public int rightFaceTexture;

    // Helper to get texture ID by face index
    public int GetTextureID(int faceIndex)
    {
        switch (faceIndex)
        {
            case 0: return backFaceTexture;
            case 1: return frontFaceTexture;
            case 2: return topFaceTexture;
            case 3: return bottomFaceTexture;
            case 4: return leftFaceTexture;
            case 5: return rightFaceTexture;
            default: return 0;
        }
    }
}

[CreateAssetMenu(fileName = "BlockDatabase", menuName = "Hytara/Block Database")]
public class BlockDatabase : ScriptableObject
{
    public BlockType[] blocks;

    public BlockType GetBlockType(byte id)
    {
        if (id >= 0 && id < blocks.Length)
            return blocks[id];
        return blocks[0]; // fallback to air
    }
}
