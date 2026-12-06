using UnityEngine;

// Alien terrain is visual-only: the original flat collider and gameplay grid are retained.
public class BattlefieldVisual : MonoBehaviour
{
    private Renderer groundRenderer;
    private MeshFilter groundFilter;
    private Mesh originalMesh, terrainMesh;
    private Material originalGround, groundMaterial, originalSky, skyMaterial;
    private Texture2D terrainTexture;
    private bool oldFog;
    private Color oldFogColor;
    private FogMode oldFogMode;
    private float oldFogDensity;
    private UnityEngine.Rendering.AmbientMode oldAmbientMode;
    private Color oldAmbientSky, oldAmbientEquator, oldAmbientGround;
    private float oldAmbientIntensity;
    private Light battlefieldSun;
    private Color oldSunColor;
    private float oldSunIntensity, oldShadowStrength;
    private LightShadows oldSunShadows;
    private Quaternion oldSunRotation;

    public void Initialize(NewGridSystem grid)
    {
        groundRenderer = grid.GetComponent<Renderer>();
        groundFilter = grid.GetComponent<MeshFilter>();
        if (groundFilter != null && groundFilter.sharedMesh != null)
        {
            originalMesh = groundFilter.sharedMesh;
            terrainMesh = MakeTerrainMesh(originalMesh.bounds);
            groundFilter.sharedMesh = terrainMesh;
        }
        if (groundRenderer != null)
        {
            originalGround = groundRenderer.sharedMaterial;
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            groundMaterial = new Material(shader);
            groundMaterial.color = Color.white;
            if (groundMaterial.HasProperty("_Smoothness")) groundMaterial.SetFloat("_Smoothness", 0.08f);
            terrainTexture = MakeTerrainTexture();
            groundMaterial.mainTexture = terrainTexture;
            groundMaterial.mainTextureScale = new Vector2(4f, 4f);
            groundRenderer.sharedMaterial = groundMaterial;
        }

        originalSky = RenderSettings.skybox;
        oldFog = RenderSettings.fog;
        oldFogColor = RenderSettings.fogColor;
        oldFogMode = RenderSettings.fogMode;
        oldFogDensity = RenderSettings.fogDensity;
        oldAmbientMode = RenderSettings.ambientMode;
        oldAmbientSky = RenderSettings.ambientSkyColor;
        oldAmbientEquator = RenderSettings.ambientEquatorColor;
        oldAmbientGround = RenderSettings.ambientGroundColor;
        oldAmbientIntensity = RenderSettings.ambientIntensity;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.48f, 0.52f, 0.64f);
        RenderSettings.ambientEquatorColor = new Color(0.32f, 0.30f, 0.36f);
        RenderSettings.ambientGroundColor = new Color(0.20f, 0.18f, 0.22f);
        RenderSettings.ambientIntensity = 1f;
        battlefieldSun = RenderSettings.sun;
        if (battlefieldSun == null)
            foreach (Light light in FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (light.type == LightType.Directional) { battlefieldSun = light; break; }
        if (battlefieldSun != null)
        {
            oldSunColor = battlefieldSun.color;
            oldSunIntensity = battlefieldSun.intensity;
            oldSunShadows = battlefieldSun.shadows;
            oldShadowStrength = battlefieldSun.shadowStrength;
            oldSunRotation = battlefieldSun.transform.rotation;
            battlefieldSun.color = new Color(1f, 0.83f, 0.68f);
            battlefieldSun.intensity = 1.2f;
            battlefieldSun.shadows = LightShadows.Soft;
            battlefieldSun.shadowStrength = 0.72f;
            battlefieldSun.transform.rotation = Quaternion.Euler(45f, -35f, 0f);
        }
        Shader skyShader = Shader.Find("Skybox/Procedural");
        if (skyShader != null)
        {
            skyMaterial = new Material(skyShader);
            skyMaterial.SetColor("_SkyTint", new Color(0.38f, 0.30f, 0.48f));
            skyMaterial.SetColor("_GroundColor", new Color(0.34f, 0.22f, 0.24f));
            skyMaterial.SetFloat("_AtmosphereThickness", 1.15f);
            skyMaterial.SetFloat("_Exposure", 1.05f);
            skyMaterial.SetFloat("_SunSize", 0.025f);
            RenderSettings.skybox = skyMaterial;
        }
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Exponential;
        RenderSettings.fogColor = new Color(0.45f, 0.33f, 0.39f);
        RenderSettings.fogDensity = 0.0025f;
    }

    private static Mesh MakeTerrainMesh(Bounds bounds)
    {
        const int divisions = 80;
        int side = divisions + 1;
        Vector3[] vertices = new Vector3[side * side];
        Vector2[] uv = new Vector2[vertices.Length];
        int[] triangles = new int[divisions * divisions * 6];
        for (int z = 0; z <= divisions; z++)
        for (int x = 0; x <= divisions; x++)
        {
            float u = x / (float)divisions, v = z / (float)divisions;
            float broad = Mathf.PerlinNoise(u * 9f + 12f, v * 9f + 37f);
            float detail = Mathf.PerlinNoise(u * 24f + 62f, v * 24f + 15f);
            // Shallow depressions keep structures and enemies aligned with the original collider.
            float depth = Mathf.Clamp01(broad * 0.7f + detail * 0.3f) * 0.045f;
            int index = z * side + x;
            vertices[index] = new Vector3(Mathf.Lerp(bounds.min.x, bounds.max.x, u), bounds.max.y - depth, Mathf.Lerp(bounds.min.z, bounds.max.z, v));
            uv[index] = new Vector2(u, v);
            if (x == divisions || z == divisions) continue;
            int triangle = (z * divisions + x) * 6;
            triangles[triangle] = index;
            triangles[triangle + 1] = index + side;
            triangles[triangle + 2] = index + 1;
            triangles[triangle + 3] = index + 1;
            triangles[triangle + 4] = index + side;
            triangles[triangle + 5] = index + side + 1;
        }
        Mesh mesh = new Mesh { name = "Alien terrain mesh" };
        mesh.vertices = vertices;
        mesh.uv = uv;
        mesh.triangles = triangles;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    private static Texture2D MakeTerrainTexture()
    {
        const int size = 256;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, true);
        texture.name = "Alien mineral terrain";
        texture.wrapMode = TextureWrapMode.Repeat;
        Color shadow = new Color(0.22f, 0.17f, 0.22f);
        Color rock = new Color(0.43f, 0.31f, 0.30f);
        Color dust = new Color(0.56f, 0.41f, 0.34f);
        Color mineral = new Color(0.22f, 0.38f, 0.40f);
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float u = x / (float)size, v = y / (float)size;
            // Periodic trigonometric coordinates prevent hard seams between terrain tiles.
            float a = u * Mathf.PI * 2f, b = v * Mathf.PI * 2f;
            float broad = Mathf.PerlinNoise(4f + Mathf.Cos(a) * 1.7f + Mathf.Sin(b), 6f + Mathf.Sin(a) * 1.7f + Mathf.Cos(b));
            float detail = Mathf.PerlinNoise(18f + Mathf.Cos(a) * 8f + Mathf.Sin(b) * 2f, 31f + Mathf.Sin(a) * 8f + Mathf.Cos(b) * 2f);
            Color color = Color.Lerp(shadow, rock, Mathf.Clamp01(broad * 0.8f + detail * 0.3f));
            color = Color.Lerp(color, dust, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.68f, 0.9f, broad)) * 0.45f);
            float vein = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.015f, 0.05f, Mathf.Abs(detail - 0.52f)));
            color = Color.Lerp(color, mineral, vein * 0.16f);
            texture.SetPixel(x, y, color);
        }
        texture.Apply(true, false);
        return texture;
    }

    private void OnDestroy()
    {
        if (groundFilter != null && groundFilter.sharedMesh == terrainMesh) groundFilter.sharedMesh = originalMesh;
        if (groundRenderer != null && groundRenderer.sharedMaterial == groundMaterial) groundRenderer.sharedMaterial = originalGround;
        if (RenderSettings.skybox == skyMaterial) RenderSettings.skybox = originalSky;
        RenderSettings.fog = oldFog;
        RenderSettings.fogColor = oldFogColor;
        RenderSettings.fogMode = oldFogMode;
        RenderSettings.fogDensity = oldFogDensity;
        RenderSettings.ambientMode = oldAmbientMode;
        RenderSettings.ambientSkyColor = oldAmbientSky;
        RenderSettings.ambientEquatorColor = oldAmbientEquator;
        RenderSettings.ambientGroundColor = oldAmbientGround;
        RenderSettings.ambientIntensity = oldAmbientIntensity;
        if (battlefieldSun != null)
        {
            battlefieldSun.color = oldSunColor;
            battlefieldSun.intensity = oldSunIntensity;
            battlefieldSun.shadows = oldSunShadows;
            battlefieldSun.shadowStrength = oldShadowStrength;
            battlefieldSun.transform.rotation = oldSunRotation;
        }
        if (terrainMesh != null) Destroy(terrainMesh);
        if (groundMaterial != null) Destroy(groundMaterial);
        if (skyMaterial != null) Destroy(skyMaterial);
        if (terrainTexture != null) Destroy(terrainTexture);
    }
}
