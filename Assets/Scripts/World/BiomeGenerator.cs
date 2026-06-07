using UnityEngine;

/// <summary>
/// Biome types for terrain generation.
/// </summary>
public enum BiomeType { Plains, Mountain, Desert }

/// <summary>
/// Hytale-inspired terrain generation with continental landmasses, 3 biomes,
/// hierarchical rivers, varied lakes, spaghetti/cheese caves, and natural oceans.
/// </summary>
public class BiomeGenerator
{
    public int seaLevel = 64;

    // ═══════════════════════════════════════════════════════════════
    // NOISE SEEDS — unique per feature for independent variation
    // ═══════════════════════════════════════════════════════════════

    // Continentalness (ocean vs land)
    private const float SEED_CONTINENT       = 7777f;
    private const float SEED_CONTINENT_WARP  = 8888f;

    // Biome selection
    private const float SEED_BIOME_TEMP      = 14141f;
    private const float SEED_BIOME_MOISTURE  = 28282f;
    private const float SEED_BIOME_MOUNTAIN  = 42424f;
    private const float SEED_BIOME_WARP_X    = 56565f;
    private const float SEED_BIOME_WARP_Z    = 70707f;

    // Terrain shape
    private const float SEED_TERRAIN_WARP    = 10101f;
    private const float SEED_CONTINENTAL     = 1000f;
    private const float SEED_MOUNTAIN_PEAK   = 5000f;
    private const float SEED_RIDGE           = 73737f;
    private const float SEED_HILLS           = 3000f;
    private const float SEED_PLATEAU         = 61616f;
    private const float SEED_DETAIL          = 7000f;
    private const float SEED_EROSION         = 4500f;
    private const float SEED_DUNE            = 84848f;
    private const float SEED_MESA            = 44556f;

    // Water systems
    private const float SEED_RIVER_WARP_X    = 11111f;
    private const float SEED_RIVER_WARP_Z    = 22222f;
    private const float SEED_RIVER_LARGE     = 33333f;
    private const float SEED_RIVER_MEDIUM    = 44444f;
    private const float SEED_RIVER_SMALL     = 55555f;
    private const float SEED_POND_SMALL      = 88881f;
    private const float SEED_LAKE_MEDIUM     = 88882f;
    private const float SEED_LAKE_LARGE      = 88883f;
    private const float SEED_LAVA_SURF       = 99999f;
    private const float SEED_UNDERGROUND_LAVA = 12345f;

    // Cave system
    private const float SEED_CAVE_A          = 15151f;
    private const float SEED_CAVE_B          = 26262f;
    private const float SEED_CHEESE          = 37373f;

    // Transition scattering
    private const float SEED_TRANSITION      = 98989f;

    // ═══════════════════════════════════════════════════════════════
    // COLUMN DATA — calculated once per (x,z) column for performance
    // ═══════════════════════════════════════════════════════════════

    public struct ColumnData
    {
        public int x;                           // World X coordinate
        public int z;                           // World Z coordinate
        public int terrainHeight;               // Final height after carving
        public int baseHeight;                  // Height before river/pond carving
        public float continentalness;           // 0 = deep ocean, 1 = deep inland
        public bool isOcean;                    // True if in ocean zone
        public bool isRiver;
        public float riverDistance;             // 0 = river center, 1 = far away
        public bool isPond;
        public bool isLavaPond;
        public bool isBeach;
        public float moisture;                 // 0 = dry, 1 = wet
        public float temperature;              // 0 = cold, 1 = hot
        public int dirtDepth;                  // 3-5 layers

        // Biome info
        public BiomeType biome;
        public BiomeType secondaryBiome;
        public float biomeBlend;               // 0 = fully primary, 1 = fully secondary
        public BiomeType effectiveSurfaceBiome;
    }

    // ═══════════════════════════════════════════════════════════════
    // MAIN ENTRY POINT — call once per (x,z) column
    // ═══════════════════════════════════════════════════════════════

    /// <summary>
    /// Pre-calculate all terrain properties for a column. Call once per (x,z).
    /// </summary>
    public ColumnData GetColumnData(int x, int z)
    {
        ColumnData col = new ColumnData();
        col.x = x;
        col.z = z;

        // Step 1: Continental shape (ocean vs land)
        col.continentalness = CalculateContinentalness(x, z);
        col.isOcean = col.continentalness < 0.40f;

        // Step 2: Determine Biome (even for oceans — affects ocean floor character)
        DetermineBiome(x, z, ref col);

        // Step 3: Base Terrain Height (continentalness-aware)
        col.baseHeight = CalculateTerrainHeight(x, z, col);

        // Step 4: Rivers (not in oceans)
        CalculateRivers(x, z, col.baseHeight, col.biome, ref col);

        // Step 5: Lakes & Ponds
        col.isPond = CheckLakesAndPonds(x, z, col.baseHeight, col.biome, col.moisture);

        // Step 6: Surface Lava (mountains only)
        col.isLavaPond = CheckSurfaceLava(x, z, col.baseHeight, col.biome);

        // Step 7: Apply carving (rivers, ponds, lava)
        col.terrainHeight = col.baseHeight;

        if (col.isRiver)
        {
            float carveDepth = Mathf.Lerp(7f, 1f, col.riverDistance);
            col.terrainHeight = Mathf.Min(col.terrainHeight, seaLevel - Mathf.FloorToInt(carveDepth));
        }

        if (col.isPond)
        {
            col.terrainHeight = Mathf.Min(col.terrainHeight, seaLevel - 2);
        }

        if (col.isLavaPond)
        {
            col.terrainHeight = Mathf.Max(col.terrainHeight - 2, seaLevel + 5);
        }

        // Step 8: Beach Detection
        col.isBeach = IsBeachArea(x, z, col);

        // Step 9: Dirt Depth (varies 3-5)
        col.dirtDepth = 3 + PseudoRandom(x, z) % 3;

        // Step 10: Effective Surface Biome (transition zone scattering)
        if (col.biomeBlend > 0.25f && col.biomeBlend < 0.75f)
        {
            float scatter = Mathf.PerlinNoise(x * 0.06f + SEED_TRANSITION, z * 0.06f + SEED_TRANSITION);
            col.effectiveSurfaceBiome = scatter > col.biomeBlend ? col.biome : col.secondaryBiome;
        }
        else
        {
            col.effectiveSurfaceBiome = col.biome;
        }

        return col;
    }

    // ═══════════════════════════════════════════════════════════════
    // CONTINENTALNESS — creates large ocean/land structure
    // ═══════════════════════════════════════════════════════════════

    /// <summary>
    /// Determines whether a position is ocean, coast, or inland.
    /// Very low frequency creates continents every ~300-800 chunks.
    /// Domain warping creates organic, curved coastlines.
    /// </summary>
    private float CalculateContinentalness(int x, int z)
    {
        // Domain warping for organic coastline shapes
        float warpX = (Mathf.PerlinNoise(x * 0.0003f + SEED_CONTINENT_WARP,
                                          z * 0.0003f + SEED_CONTINENT_WARP) - 0.5f) * 500f;
        float warpZ = (Mathf.PerlinNoise(x * 0.0003f + SEED_CONTINENT_WARP + 100f,
                                          z * 0.0003f + SEED_CONTINENT_WARP + 100f) - 0.5f) * 500f;
        float wx = x + warpX;
        float wz = z + warpZ;

        // Two octaves — large continents + medium-scale coastline detail
        float c1 = Mathf.PerlinNoise(wx * 0.00015f + SEED_CONTINENT, wz * 0.00015f + SEED_CONTINENT);
        float c2 = Mathf.PerlinNoise(wx * 0.0004f + SEED_CONTINENT + 500f, wz * 0.0004f + SEED_CONTINENT + 500f);

        return c1 * 0.7f + c2 * 0.3f;
    }

    // ═══════════════════════════════════════════════════════════════
    // BIOME SELECTION — domain-warped noise for organic biome shapes
    // ═══════════════════════════════════════════════════════════════

    /// <summary>
    /// Determines biome type, secondary biome, and blend factor.
    /// Uses domain-warped Perlin noise for natural, organic biome boundaries.
    /// Distribution: Plains ~55%, Mountain ~25%, Desert ~20%.
    /// </summary>
    private void DetermineBiome(int x, int z, ref ColumnData col)
    {
        // Domain warping — organic, curved biome borders
        float warpX = (Mathf.PerlinNoise(x * 0.0005f + SEED_BIOME_WARP_X,
                                          z * 0.0005f + SEED_BIOME_WARP_X) - 0.5f) * 350f;
        float warpZ = (Mathf.PerlinNoise(x * 0.0005f + SEED_BIOME_WARP_Z,
                                          z * 0.0005f + SEED_BIOME_WARP_Z) - 0.5f) * 350f;
        float wx = x + warpX;
        float wz = z + warpZ;

        // Large-scale biome noise (freq ~0.0006-0.0008 → biome regions of 1200-1700 blocks)
        float biomeTemp = Mathf.PerlinNoise(wx * 0.0007f + SEED_BIOME_TEMP,
                                             wz * 0.0007f + SEED_BIOME_TEMP);
        float biomeMoisture = Mathf.PerlinNoise(wx * 0.0008f + SEED_BIOME_MOISTURE,
                                                 wz * 0.0008f + SEED_BIOME_MOISTURE);
        float mountainNoise = Mathf.PerlinNoise(wx * 0.0006f + SEED_BIOME_MOUNTAIN,
                                                 wz * 0.0006f + SEED_BIOME_MOUNTAIN);

        col.temperature = biomeTemp;
        col.moisture = biomeMoisture;

        // ── Calculate biome weights ──

        // Desert: hot AND dry
        float desertWeight = SmoothStep01((biomeTemp - 0.52f) * 5.5f)
                           * SmoothStep01((0.48f - biomeMoisture) * 5.5f);

        // Mountain: high mountain noise
        float mountainWeight = SmoothStep01((mountainNoise - 0.52f) * 4.5f);

        // Prevent desert+mountain overlap
        if (desertWeight > 0.1f && mountainWeight > 0.1f)
        {
            float suppressFactor = 1f - Mathf.Min(desertWeight, mountainWeight) * 0.8f;
            desertWeight *= suppressFactor;
            mountainWeight *= suppressFactor;
        }

        // Plains = remainder (naturally ~55%)
        float plainsWeight = Mathf.Clamp01(1f - desertWeight - mountainWeight);

        // Assign primary/secondary biome
        AssignBiomes(plainsWeight, mountainWeight, desertWeight, ref col);

        // Smooth blend for natural transitions
        col.biomeBlend = Mathf.SmoothStep(0f, 1f, col.biomeBlend);
    }

    /// <summary>
    /// Assigns primary/secondary biome based on weights and calculates blend factor.
    /// </summary>
    private void AssignBiomes(float plains, float mountain, float desert, ref ColumnData col)
    {
        if (desert >= mountain && desert >= plains)
        {
            col.biome = BiomeType.Desert;
            if (mountain > plains)
            {
                col.secondaryBiome = BiomeType.Mountain;
                col.biomeBlend = Mathf.Clamp01(mountain / (desert + 0.001f));
            }
            else
            {
                col.secondaryBiome = BiomeType.Plains;
                col.biomeBlend = Mathf.Clamp01(plains / (desert + 0.001f));
            }
        }
        else if (mountain >= desert && mountain >= plains)
        {
            col.biome = BiomeType.Mountain;
            if (desert > plains)
            {
                col.secondaryBiome = BiomeType.Desert;
                col.biomeBlend = Mathf.Clamp01(desert / (mountain + 0.001f));
            }
            else
            {
                col.secondaryBiome = BiomeType.Plains;
                col.biomeBlend = Mathf.Clamp01(plains / (mountain + 0.001f));
            }
        }
        else
        {
            col.biome = BiomeType.Plains;
            if (mountain > desert)
            {
                col.secondaryBiome = BiomeType.Mountain;
                col.biomeBlend = Mathf.Clamp01(mountain / (plains + 0.001f));
            }
            else
            {
                col.secondaryBiome = BiomeType.Desert;
                col.biomeBlend = Mathf.Clamp01(desert / (plains + 0.001f));
            }
        }
    }

    // ═══════════════════════════════════════════════════════════════
    // TERRAIN HEIGHT — continental-aware, per-biome profiles
    // ═══════════════════════════════════════════════════════════════

    /// <summary>
    /// Computes terrain height using continentalness for ocean/land separation
    /// and biome-specific height profiles for land areas.
    /// </summary>
    private int CalculateTerrainHeight(int x, int z, ColumnData col)
    {
        // ── Deep Ocean Floor ──
        if (col.continentalness < 0.35f)
        {
            float depth = Mathf.InverseLerp(0.10f, 0.35f, col.continentalness);
            float oceanFloor = Mathf.Lerp(20f, 45f, depth); // Deeper oceans

            // Underwater terrain variation
            float oceanDetail = Mathf.PerlinNoise(x * 0.004f + 9999f, z * 0.004f + 9999f);
            oceanFloor += (oceanDetail - 0.5f) * 8f;

            return Mathf.Clamp(Mathf.FloorToInt(oceanFloor), 1, VoxelData.ChunkHeight - 1);
        }

        // ── Land Height (biome-blended) ──
        float landHeight;
        float primaryHeight = CalculateBiomeHeight(x, z, col.biome);
        float secondaryHeight = CalculateBiomeHeight(x, z, col.secondaryBiome);
        landHeight = Mathf.Lerp(primaryHeight, secondaryHeight, col.biomeBlend);

        // ── Coastline Transition ──
        if (col.continentalness < 0.45f)
        {
            float coastT = Mathf.InverseLerp(0.35f, 0.45f, col.continentalness);
            float shoreHeight = seaLevel + 1f;
            landHeight = Mathf.Lerp(shoreHeight, landHeight, SmoothStep01(coastT));
        }

        return Mathf.Clamp(Mathf.FloorToInt(landHeight), 1, VoxelData.ChunkHeight - 1);
    }

    private float CalculateBiomeHeight(int x, int z, BiomeType biome)
    {
        switch (biome)
        {
            case BiomeType.Plains:   return CalculatePlainsHeight(x, z);
            case BiomeType.Mountain: return CalculateMountainHeight(x, z);
            case BiomeType.Desert:   return CalculateDesertHeight(x, z);
            default:                 return CalculatePlainsHeight(x, z);
        }
    }

    // ─── PLAINS: Peaceful open grasslands with gentle rolling hills ───
    private float CalculatePlainsHeight(int x, int z)
    {
        float wx = x;
        float wz = z;

        float baseHeight = seaLevel + 1f;

        // Wide, gentle lowlands (mostly flat, occasional gentle hills up to +12)
        float lowland = Mathf.PerlinNoise(wx * 0.003f + SEED_HILLS, wz * 0.003f + SEED_HILLS);
        float hills = Mathf.Pow(lowland, 2.5f) * 14f; 

        // Micro surface detail
        float detail = Mathf.PerlinNoise(wx * 0.03f + SEED_DETAIL, wz * 0.03f + SEED_DETAIL);
        detail = (detail - 0.5f) * 1.5f;

        return baseHeight + hills + detail;
    }

    // ─── MOUNTAIN: Epic sheer cliffs and extreme elevation ───
    private float CalculateMountainHeight(int x, int z)
    {
        float wx = x;
        float wz = z;

        float baseHeight = seaLevel + 4f;

        // Extreme hills base shape: creates massive plateaus and deep valleys
        float mountainNoise = Mathf.PerlinNoise(wx * 0.0025f + SEED_CONTINENTAL, wz * 0.0025f + SEED_CONTINENTAL);
        
        // Use smoothstep to create steep, sheer cliff transitions between valleys and plateaus
        float cliffs = Mathf.SmoothStep(0.35f, 0.65f, mountainNoise);
        float peaks = cliffs * 90f; // Peaks up to +90 (height ~158)

        // Add medium ridges/bumps on top of the base shape
        float ridgeNoise = Mathf.PerlinNoise(wx * 0.008f + SEED_RIDGE, wz * 0.008f + SEED_RIDGE);
        float ridges = Mathf.Pow(ridgeNoise, 2f) * 35f;

        // Rocky surface detail
        float detail = Mathf.PerlinNoise(wx * 0.025f + SEED_DETAIL, wz * 0.025f + SEED_DETAIL);
        detail = (detail - 0.5f) * 4f;

        return baseHeight + peaks + ridges + detail;
    }

    // ─── DESERT: Wide sand dunes ───
    private float CalculateDesertHeight(int x, int z)
    {
        float wx = x;
        float wz = z;

        float baseHeight = seaLevel + 2f;

        // Sweeping rolling dunes
        float duneNoise = Mathf.PerlinNoise(wx * 0.004f + SEED_DUNE, wz * 0.004f + SEED_DUNE);
        float dunes = Mathf.Pow(duneNoise, 1.8f) * 16f; 

        // Subtle wind ripples
        float ripple = Mathf.PerlinNoise(wx * 0.05f + SEED_DETAIL, wz * 0.05f + SEED_DETAIL);
        ripple = (ripple - 0.5f) * 1.5f;

        return baseHeight + dunes + ripple;
    }

    /// <summary>
    /// Get base terrain height at a position (used for player spawn).
    /// Returns height BEFORE river/pond carving.
    /// </summary>
    public int GetTerrainHeight(int x, int z)
    {
        ColumnData col = new ColumnData();
        col.x = x;
        col.z = z;
        col.continentalness = CalculateContinentalness(x, z);
        col.isOcean = col.continentalness < 0.40f;
        DetermineBiome(x, z, ref col);
        return CalculateTerrainHeight(x, z, col);
    }

    // ═══════════════════════════════════════════════════════════════
    // BLOCK SELECTION — biome-aware surface and underground rules
    // ═══════════════════════════════════════════════════════════════

    /// <summary>
    /// Get block at position Y using pre-calculated column data.
    /// </summary>
    public byte GetBlockAtY(ColumnData col, int y)
    {
        // ─── Above Terrain ───
        if (y > col.terrainHeight)
        {
            // Surface lava pond
            if (col.isLavaPond && y <= col.baseHeight && y >= col.terrainHeight - 1)
                return (byte)BlockID.Lava;

            // River/pond water fill
            if ((col.isRiver || col.isPond) && y <= seaLevel)
                return (byte)BlockID.Water;

            // Ocean/sea water
            if (y <= seaLevel)
                return (byte)BlockID.Water;

            return (byte)BlockID.Air;
        }

        // ─── Bedrock at Y=0 ───
        if (y == 0)
            return (byte)BlockID.Bedrock;

        // ─── Cave System ───
        // Carve caves underground, skip ocean floors and near-surface
        if (!col.isOcean && y > 1 && y < col.terrainHeight - 4)
        {
            if (IsCave(col.x, y, col.z, col.biome))
            {
                // Lava fills cave floors below Y 12
                if (y < 12) return (byte)BlockID.Lava;
                return (byte)BlockID.Air;
            }
        }

        // ─── Magma Stone below Y 15 ───
        if (y < 15)
        {
            // Underground lava pools below Y 12
            if (y < 12)
            {
                float lavaNoise = Mathf.PerlinNoise(col.x * 0.08f + SEED_UNDERGROUND_LAVA,
                                                     col.z * 0.08f + SEED_UNDERGROUND_LAVA);
                float lavaY = Mathf.PerlinNoise(y * 0.15f + SEED_UNDERGROUND_LAVA + 500f,
                                                 col.x * 0.05f + 500f);
                if (lavaNoise > 0.7f && lavaY > 0.55f)
                    return (byte)BlockID.Lava;
            }
            return (byte)BlockID.MagmaStone;
        }

        // ─── Deepstone below Y 40 ───
        if (y < 40)
            return (byte)BlockID.Deepstone;

        // ─── Surface & Near-Surface Logic ───
        int depthFromSurface = col.terrainHeight - y;
        BiomeType surfaceBiome = col.effectiveSurfaceBiome;

        // Top surface block
        if (y == col.terrainHeight)
        {
            // Ocean floor
            if (col.isOcean)
            {
                float oceanVar = Mathf.PerlinNoise(col.x * 0.1f + 4444f, col.z * 0.1f + 4444f);
                if (oceanVar > 0.72f) return (byte)BlockID.Clay;
                if (oceanVar < 0.18f) return (byte)BlockID.Gravel;
                return (byte)BlockID.Sand;
            }

            // River bed
            if (col.isRiver)
            {
                if (col.riverDistance < 0.3f)
                    return (byte)BlockID.Gravel;
                if (col.riverDistance < 0.6f)
                    return (byte)BlockID.Clay;
                return (byte)BlockID.Sand;
            }

            // Pond bed
            if (col.isPond)
                return (byte)BlockID.Clay;

            // Beach or underwater surface
            if (col.isBeach || col.terrainHeight < seaLevel)
            {
                if (col.terrainHeight < seaLevel && col.terrainHeight >= seaLevel - 5)
                {
                    float underwaterVar = Mathf.PerlinNoise(col.x * 0.12f + 4444f, col.z * 0.12f + 4444f);
                    if (underwaterVar > 0.65f) return (byte)BlockID.Clay;
                    if (underwaterVar < 0.25f) return (byte)BlockID.Gravel;
                }
                return (byte)BlockID.Sand;
            }

            // Biome-specific surface
            return GetSurfaceBlock(surfaceBiome, col);
        }

        // Sub-surface layers (1-5 blocks below surface)
        if (depthFromSurface <= col.dirtDepth)
        {
            // Under beach/river/ocean = sandstone
            if (col.isBeach || col.isRiver || col.isOcean || col.terrainHeight < seaLevel)
                return (byte)BlockID.Sandstone;

            // Biome-specific sub-surface
            return GetSubSurfaceBlock(surfaceBiome, col);
        }

        // ─── Deep Underground: Stone ───
        return (byte)BlockID.Stone;
    }

    /// <summary>
    /// Returns the surface block for a specific biome.
    /// </summary>
    private byte GetSurfaceBlock(BiomeType biome, ColumnData col)
    {
        switch (biome)
        {
            case BiomeType.Plains:
                return (byte)BlockID.Grass;

            case BiomeType.Mountain:
                // Minecraft Extreme Hills style: large stone patches, grass on flatter areas
                float slopeNoise = Mathf.PerlinNoise(col.x * 0.04f + 3333f, col.z * 0.04f + 3333f);
                if (col.baseHeight > seaLevel + 25)
                {
                    // Mostly stone cliffs, occasional grass patches
                    return slopeNoise > 0.25f ? (byte)BlockID.Stone : (byte)BlockID.Grass;
                }
                else
                {
                    // Mostly grass, occasional stone patches
                    return slopeNoise > 0.75f ? (byte)BlockID.Stone : (byte)BlockID.Grass;
                }

            case BiomeType.Desert:
                // Occasional exposed sandstone on mesas
                if (col.baseHeight > seaLevel + 18)
                {
                    float exposed = Mathf.PerlinNoise(col.x * 0.06f + SEED_MESA + 200f,
                                                       col.z * 0.06f + SEED_MESA + 200f);
                    if (exposed > 0.7f) return (byte)BlockID.Sandstone;
                }
                return (byte)BlockID.Sand;

            default:
                return (byte)BlockID.Grass;
        }
    }

    /// <summary>
    /// Returns the sub-surface block for a specific biome.
    /// </summary>
    private byte GetSubSurfaceBlock(BiomeType biome, ColumnData col)
    {
        switch (biome)
        {
            case BiomeType.Plains:
                return (byte)BlockID.Dirt;

            case BiomeType.Mountain:
                // Rocky mountains have thin soil at high elevation
                if (col.baseHeight > seaLevel + 35)
                    return (byte)BlockID.Stone;
                return (byte)BlockID.Dirt;

            case BiomeType.Desert:
                return (byte)BlockID.Sandstone;

            default:
                return (byte)BlockID.Dirt;
        }
    }

    // ═══════════════════════════════════════════════════════════════
    // RIVER SYSTEM — hierarchical: small streams → medium → large
    // ═══════════════════════════════════════════════════════════════

    /// <summary>
    /// Three-tier river system with domain-warped noise for natural curves.
    /// Large rivers connect to oceans, small streams start in mountains.
    /// Biome-modulated: wide in plains, narrow in mountains, rare in deserts.
    /// </summary>
    private void CalculateRivers(int x, int z, int terrainHeight, BiomeType biome, ref ColumnData col)
    {
        // No rivers in oceans or deep underwater
        if (col.isOcean || terrainHeight <= seaLevel - 3)
        {
            col.isRiver = false;
            col.riverDistance = 1f;
            return;
        }

        // Domain warping for natural river curves
        float warpX = Mathf.PerlinNoise(x * 0.003f + SEED_RIVER_WARP_X,
                                         z * 0.003f + SEED_RIVER_WARP_X) * 80f;
        float warpZ = Mathf.PerlinNoise(x * 0.003f + SEED_RIVER_WARP_Z,
                                         z * 0.003f + SEED_RIVER_WARP_Z) * 80f;
        float wx = x + warpX;
        float wz = z + warpZ;

        // Height-based width (wider at low elevations, narrow at high)
        float heightAboveSea = Mathf.Max(0, terrainHeight - seaLevel);
        float heightFactor = 1f - Mathf.Clamp01(heightAboveSea / 50f);

        // ── Large Rivers (every ~260 chunks, width 12-20 blocks) ──
        float largeNoise = Mathf.PerlinNoise(wx * 0.0012f + SEED_RIVER_LARGE,
                                              wz * 0.0012f + SEED_RIVER_LARGE);
        float largeDist = Mathf.Abs(largeNoise - 0.5f) * 2f;
        float largeWidth = Mathf.Lerp(0.04f, 0.12f, heightFactor);

        // ── Medium Rivers (every ~78 chunks, width 5-10 blocks) ──
        float medNoise = Mathf.PerlinNoise(wx * 0.004f + SEED_RIVER_MEDIUM,
                                            wz * 0.004f + SEED_RIVER_MEDIUM);
        float medDist = Mathf.Abs(medNoise - 0.5f) * 2f;
        float medWidth = Mathf.Lerp(0.025f, 0.06f, heightFactor);

        // ── Small Streams (every ~26 chunks, width 2-4 blocks) ──
        float smallNoise = Mathf.PerlinNoise(wx * 0.012f + SEED_RIVER_SMALL,
                                              wz * 0.012f + SEED_RIVER_SMALL);
        float smallDist = Mathf.Abs(smallNoise - 0.5f) * 2f;
        float smallWidth = 0.02f;

        // ── Biome modulation ──
        float biomeScale = 1f;
        switch (biome)
        {
            case BiomeType.Plains:   biomeScale = 1.3f;  break; // Wider rivers
            case BiomeType.Mountain: biomeScale = 0.7f;  break; // Narrower
            case BiomeType.Desert:   biomeScale = 0.10f; break; // Very rare
        }

        largeWidth *= biomeScale;
        medWidth *= biomeScale;
        smallWidth *= biomeScale;

        // ── Check each river tier ──
        float bestDist = 1f;
        bool isAnyRiver = false;

        if (largeDist < largeWidth)
        {
            isAnyRiver = true;
            bestDist = Mathf.Min(bestDist, largeDist / largeWidth);
        }

        if (medDist < medWidth)
        {
            isAnyRiver = true;
            bestDist = Mathf.Min(bestDist, medDist / medWidth);
        }

        // Small streams only at higher elevations (they start in mountains)
        if (smallDist < smallWidth && heightAboveSea > 8)
        {
            isAnyRiver = true;
            bestDist = Mathf.Min(bestDist, smallDist / smallWidth);
        }

        col.isRiver = isAnyRiver;
        col.riverDistance = bestDist;
    }

    // ═══════════════════════════════════════════════════════════════
    // LAKES & PONDS — three tiers: small ponds, medium, large lakes
    // ═══════════════════════════════════════════════════════════════

    /// <summary>
    /// Three-tier lake system. Small ponds are common, large lakes are rare.
    /// Lakes prefer valleys and plains. Desert has very rare oases.
    /// </summary>
    private bool CheckLakesAndPonds(int x, int z, int terrainHeight, BiomeType biome, float moisture)
    {
        // Only on land above sea level, not too high
        if (terrainHeight <= seaLevel + 1 || terrainHeight > seaLevel + 30)
            return false;

        // Don't generate in ocean zones
        // (isOcean not directly available here, but terrain > seaLevel means land)

        // ── Small Ponds (every ~20-50 chunks) ──
        float smallPond = Mathf.PerlinNoise(x * 0.05f + SEED_POND_SMALL,
                                             z * 0.05f + SEED_POND_SMALL);

        // ── Medium Lakes (every ~50-120 chunks) ──
        float medLake = Mathf.PerlinNoise(x * 0.02f + SEED_LAKE_MEDIUM,
                                           z * 0.02f + SEED_LAKE_MEDIUM);

        // ── Large Lakes (every ~120-250 chunks) ──
        float largeLake = Mathf.PerlinNoise(x * 0.008f + SEED_LAKE_LARGE,
                                             z * 0.008f + SEED_LAKE_LARGE);

        // Biome-specific thresholds (lower = more lakes)
        float smallT, medT, largeT;
        switch (biome)
        {
            case BiomeType.Plains:
                smallT = Mathf.Lerp(0.86f, 0.82f, moisture); // More ponds in wet areas
                medT = 0.88f;
                largeT = 0.91f;
                break;
            case BiomeType.Mountain:
                smallT = 0.90f;  // Rare alpine ponds
                medT = 0.93f;
                largeT = 0.96f;
                break;
            case BiomeType.Desert:
                smallT = 0.94f;  // Very rare oases
                medT = 0.97f;
                largeT = 0.99f;  // Almost never
                break;
            default:
                smallT = 0.87f;
                medT = 0.90f;
                largeT = 0.93f;
                break;
        }

        return smallPond > smallT || medLake > medT || largeLake > largeT;
    }

    // ═══════════════════════════════════════════════════════════════
    // SURFACE LAVA — mountain biome only, rare and dramatic
    // ═══════════════════════════════════════════════════════════════

    /// <summary>
    /// Rare surface lava ponds only in mountain areas at high elevations.
    /// </summary>
    private bool CheckSurfaceLava(int x, int z, int terrainHeight, BiomeType biome)
    {
        if (biome != BiomeType.Mountain)
            return false;

        if (terrainHeight < seaLevel + 35)
            return false;

        float lava = Mathf.PerlinNoise(x * 0.03f + SEED_LAVA_SURF, z * 0.03f + SEED_LAVA_SURF);
        return lava > 0.89f;
    }

    // ═══════════════════════════════════════════════════════════════
    // BEACH DETECTION — coastlines, river banks, lake shores
    // ═══════════════════════════════════════════════════════════════

    /// <summary>
    /// Detects beach areas near water bodies. Uses continentalness for coast beaches.
    /// </summary>
    private bool IsBeachArea(int x, int z, ColumnData col)
    {
        int height = col.terrainHeight;

        // ── Coastal beaches (continental shorelines) ──
        if (col.continentalness >= 0.35f && col.continentalness <= 0.55f)
        {
            int beachRange = col.biome == BiomeType.Desert ? 5 : 3;
            if (height >= seaLevel - 2 && height <= seaLevel + beachRange)
            {
                float beachNoise = Mathf.PerlinNoise(x * 0.025f + 6666f, z * 0.025f + 6666f);
                if (beachNoise > 0.3f)
                    return true;
            }
        }

        // ── Inland beaches near water ──
        if (!col.isOcean)
        {
            int beachRange = col.biome == BiomeType.Desert ? 5 : 3;
            if (height >= seaLevel - 2 && height <= seaLevel + beachRange)
            {
                float beachNoise = Mathf.PerlinNoise(x * 0.025f + 6666f, z * 0.025f + 6666f);
                if (beachNoise > 0.4f)
                    return true;
            }
        }

        // ── River banks ──
        if (col.isRiver && col.riverDistance > 0.6f)
            return true;

        return false;
    }

    // ═══════════════════════════════════════════════════════════════
    // CAVE SYSTEM — spaghetti tunnels + cheese caverns
    // ═══════════════════════════════════════════════════════════════

    /// <summary>
    /// Two-type cave system:
    ///   Spaghetti caves: Two 3D noise channels, tunnel where both ≈ 0.5 (winding tunnels).
    ///   Cheese caves: Large open caverns deep underground (single noise threshold).
    /// Mountain = larger caves, Plains = smaller caves.
    /// </summary>
    private bool IsCave(int x, int y, int z, BiomeType biome)
    {
        // ── Spaghetti Caves (winding tunnels) ──
        float n1 = Get3DNoise(x * 0.03f + SEED_CAVE_A, y * 0.03f, z * 0.03f);
        float n2 = Get3DNoise(x * 0.035f + SEED_CAVE_B, y * 0.035f, z * 0.035f);

        float d1 = Mathf.Abs(n1 - 0.5f);
        float d2 = Mathf.Abs(n2 - 0.5f);

        float spaghettiThreshold;
        switch (biome)
        {
            case BiomeType.Mountain: spaghettiThreshold = 0.06f; break; // Wider tunnels
            case BiomeType.Desert:   spaghettiThreshold = 0.05f; break; // Medium
            default:                 spaghettiThreshold = 0.04f; break; // Narrow tunnels
        }

        if (d1 < spaghettiThreshold && d2 < spaghettiThreshold)
            return true;

        // ── Cheese Caves (large open caverns, deep underground only) ──
        if (y < 50)
        {
            float cheese = Get3DNoise(x * 0.02f + SEED_CHEESE, y * 0.025f, z * 0.02f);
            float cheeseThreshold = biome == BiomeType.Mountain ? 0.68f : 0.72f;
            if (cheese > cheeseThreshold)
                return true;
        }

        return false;
    }

    // ═══════════════════════════════════════════════════════════════
    // UTILITIES
    // ═══════════════════════════════════════════════════════════════

    /// <summary>
    /// 3D Perlin Noise approximation: averages 3 orthogonal 2D noise planes.
    /// </summary>
    private float Get3DNoise(float x, float y, float z)
    {
        float xy = Mathf.PerlinNoise(x, y);
        float xz = Mathf.PerlinNoise(x, z + 123.45f);
        float yz = Mathf.PerlinNoise(y, z + 678.90f);
        return (xy + xz + yz) / 3f;
    }

    /// <summary>
    /// Deterministic pseudo-random hash for consistent results per position.
    /// </summary>
    private int PseudoRandom(int x, int z)
    {
        int n = x * 374761393 + z * 668265263;
        n = (n ^ (n >> 13)) * 1274126177;
        return Mathf.Abs(n);
    }

    /// <summary>
    /// Smooth step: 0 below 0, 1 above 1, smooth S-curve between.
    /// </summary>
    private float SmoothStep01(float t)
    {
        t = Mathf.Clamp01(t);
        return t * t * (3f - 2f * t);
    }

    /// <summary>
    /// Legacy method for compatibility — uses GetColumnData internally.
    /// </summary>
    public byte GetBlockAtPosition(int x, int y, int z)
    {
        ColumnData col = GetColumnData(x, z);
        return GetBlockAtY(col, y);
    }
}
