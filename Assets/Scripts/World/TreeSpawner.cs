using UnityEngine;
using System.Collections.Generic;

[System.Serializable]
public struct BlockIDMapping
{
    public string blockName;
    public BlockID blockID;
}

public class TreeSpawner : MonoBehaviour
{
    [Header("Tree JSON Variants")]
    [Tooltip("Add all your Oak Tree JSON TextAssets here.")]
    public List<TextAsset> treeJsonFiles = new List<TextAsset>();

    [Header("Block ID Mappings")]
    [Tooltip("Map the JSON block names to the BlockID enum.")]
    public List<BlockIDMapping> blockMappings = new List<BlockIDMapping>();

    [Header("Spawning Rules")]
    [Tooltip("Chance to spawn a tree on a valid grass block (0.0 = 0%, 1.0 = 100%).")]
    [Range(0f, 1f)]
    public float spawnChance = 0.015f; // 1.5% default

    [Tooltip("Minimum distance in blocks between two trees.")]
    public int minSpacing = 15;

    // Cache the parsed JSON data for fast access during chunk generation
    [HideInInspector]
    public List<TreeStructure> cachedTrees = new List<TreeStructure>();

    private Dictionary<string, BlockID> blockIdDict = new Dictionary<string, BlockID>();

    void Awake()
    {
        InitializeCache();
    }

    public void InitializeCache()
    {
        // 1. Build the dictionary for fast lookup
        blockIdDict.Clear();
        foreach (var mapping in blockMappings)
        {
            if (!blockIdDict.ContainsKey(mapping.blockName))
            {
                blockIdDict.Add(mapping.blockName, mapping.blockID);
            }
        }

        // 2. Parse all JSON files
        cachedTrees.Clear();
        foreach (var jsonAsset in treeJsonFiles)
        {
            if (jsonAsset == null) continue;

            string jsonString = jsonAsset.text.Trim();

            // Handle pure JSON arrays by wrapping them in an object
            if (jsonString.StartsWith("["))
            {
                jsonString = "{\"blocks\":" + jsonString + "}";
            }

            TreeStructure treeData = JsonUtility.FromJson<TreeStructure>(jsonString);
            if (treeData != null && treeData.blocks != null && treeData.blocks.Count > 0)
            {
                cachedTrees.Add(treeData);
            }
        }
    }

    public BlockID GetBlockIDForName(string blockName)
    {
        if (blockIdDict.TryGetValue(blockName, out BlockID id))
        {
            return id;
        }

        BlockID fallbackId = BlockID.Air;

        // Auto-fallback logic to save you from manually mapping 10+ different JSON names
        if (blockName.Contains("Wood_Oak")) fallbackId = BlockID.OakWood;
        else if (blockName.Contains("Plant_Leaves")) fallbackId = BlockID.OakLeaves;
        else if (blockName.Contains("Plant_Vine")) fallbackId = BlockID.OakLeaves;

        // Cache the result so we never run string Contains for this block again
        blockIdDict[blockName] = fallbackId;

        return fallbackId;
    }
}
