using UnityEngine;

[RequireComponent(typeof(Camera))]
public class WorldAtmosphere : MonoBehaviour
{
    [Header("Atmosphere Settings")]
    public Color skyColor = new Color(0.45f, 0.75f, 1f); // Bright blue sky
    public Color fogColor = new Color(0.55f, 0.78f, 0.95f); // Light blue atmospheric fog
    
    [Header("Lighting Settings")]
    public Color ambientColor = new Color(0.6f, 0.6f, 0.65f); // Soft ambient light

    private WorldGenerator worldGen;
    private Camera cam;

    void Start()
    {
        cam = GetComponent<Camera>();
        worldGen = FindAnyObjectByType<WorldGenerator>();

        SetupAtmosphere();
    }

    void SetupAtmosphere()
    {
        // Set camera background to sky color
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = skyColor;

        // Setup Atmospheric Fog
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = fogColor;

        // Calculate fog distances based on render distance
        if (worldGen != null)
        {
            float maxViewDistance = worldGen.viewDistanceInChunks * VoxelData.ChunkWidth;
            
            // Push fog further back so nearby blocks are clear
            RenderSettings.fogStartDistance = maxViewDistance * 0.7f;
            RenderSettings.fogEndDistance = maxViewDistance;
            
            cam.farClipPlane = maxViewDistance + 20f;
        }
        else
        {
            RenderSettings.fogStartDistance = 100f;
            RenderSettings.fogEndDistance = 200f;
        }
    }
}
