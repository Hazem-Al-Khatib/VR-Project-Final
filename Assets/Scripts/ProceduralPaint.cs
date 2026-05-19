using UnityEngine;

[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class ProceduralPaint : MonoBehaviour
{
    [Header("Bucket Interior Dimensions")]
    public float innerRadius = 0.88f;  // Adjust slightly smaller than your ProBuilder inner wall
    public float bucketFloorY = -0.9f; // Local Y position of the inside bottom floor
    
    [Header("Fluid Fill Level")]
    [Range(0f, 1f)]
    public float fillPercentage = 1f; // 0 = empty, 1 = full to the top rim
    public float maxFluidHeight = 1.5f; // Max vertical height space inside the bucket
    
    [Header("Visual Styling")]
    public Material paintMaterial;      // Create a shiny, colorful material in your project assets

    private MeshFilter meshFilter;
    private Mesh mesh;


    void Start()
    {
        meshFilter = GetComponent<MeshFilter>();
        mesh = new Mesh();
        mesh.name = "FixedPaintMesh";
        meshFilter.mesh = mesh;

        MeshRenderer renderer = GetComponent<MeshRenderer>();
        if (paintMaterial != null) {
            renderer.material = paintMaterial;
        }

        GeneratePaintMesh();
    }

    void Update()
    {
        // Keep this active in Update so you can tune it in the inspector
        GeneratePaintMesh();
    }

    void GeneratePaintMesh()
    {
        float currentHeight = maxFluidHeight * fillPercentage;
        int segments = 32; // Higher resolution for smoother circles

        // To fix lighting and rendering errors, we separate the side vertices from top vertices
        int sideVertCount = segments * 2;
        int capVertCount = segments + 1; // Perimeter + Center point
        int totalVertices = sideVertCount + capVertCount;

        Vector3[] vertices = new Vector3[totalVertices];
        Vector2[] uvs = new Vector2[totalVertices]; // Added UVs so lighting shades it correctly

        float topLocalY = bucketFloorY + currentHeight;

        // --- STEP 1: GENERATE SIDE WALL VERTICES ---
        for (int i = 0; i < segments; i++)
        {
            float angle = (i / (float)segments) * Mathf.PI * 2f;
            float x = Mathf.Cos(angle) * innerRadius;
            float z = Mathf.Sin(angle) * innerRadius;

            // Bottom Ring (Indices 0 to segments - 1)
            vertices[i] = new Vector3(x, bucketFloorY, z);
            uvs[i] = new Vector2((float)i / segments, 0f);

            // Top Ring (Indices segments to 2*segments - 1)
            vertices[i + segments] = new Vector3(x, topLocalY, z);
            uvs[i + segments] = new Vector2((float)i / segments, 1f);
        }

        // --- STEP 2: GENERATE TOP CAP VERTICES (Isolated for lighting normals) ---
        int capStartIdx = sideVertCount;
        for (int i = 0; i < segments; i++)
        {
            float angle = (i / (float)segments) * Mathf.PI * 2f;
            float x = Mathf.Cos(angle) * innerRadius;
            float z = Mathf.Sin(angle) * innerRadius;

            vertices[capStartIdx + i] = new Vector3(x, topLocalY, z);
            // Map UVs in a 0-1 square circle range
            uvs[capStartIdx + i] = new Vector2((x / innerRadius + 1f) * 0.5f, (z / innerRadius + 1f) * 0.5f);
        }

        // Top Cap Center Point (Absolute Last Index)
        int centerVertexIndex = totalVertices - 1;
        vertices[centerVertexIndex] = new Vector3(0f, topLocalY, 0f);
        uvs[centerVertexIndex] = new Vector2(0.5f, 0.5f);

        // --- STEP 3: CONSTRUCT TRIANGLES MATRIX ---
        int sideTriCount = segments * 6;
        int capTriCount = segments * 3;
        int[] triangles = new int[sideTriCount + capTriCount];

        int tIdx = 0;

        // Connect Side Walls (Looking from outside-in/top-down)
        for (int i = 0; i < segments; i++)
        {
            int next = (i + 1) % segments;

            triangles[tIdx++] = i;
            triangles[tIdx++] = i + segments;
            triangles[tIdx++] = next + segments;

            triangles[tIdx++] = i;
            triangles[tIdx++] = next + segments;
            triangles[tIdx++] = next;
        }

        // Connect Top Cap Circle (FLIPPED WINDING ORDER TO FACE UPWARDS)
        for (int i = 0; i < segments; i++)
        {
            int next = (i + 1) % segments;

            // Notice the sequence change: Center -> Next Perimeter -> Current Perimeter
            // This forces Unity to render the front face upward toward your camera lens
            triangles[tIdx++] = centerVertexIndex;
            triangles[tIdx++] = capStartIdx + next;
            triangles[tIdx++] = capStartIdx + i;
        }

        // --- STEP 4: COMMIT TO ENGINE ---
        mesh.Clear();
        mesh.vertices = vertices;
        mesh.uv = uvs;
        mesh.triangles = triangles;
        
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
    }
}
