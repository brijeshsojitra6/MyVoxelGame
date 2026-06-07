using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class TreeBlock
{
    public int x;
    public int y;
    public int z;
    public string name;
}

[System.Serializable]
public class TreeStructure
{
    public int anchorX;
    public int anchorY;
    public int anchorZ;
    public List<TreeBlock> blocks;
}
