using UnityEngine;

[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class VolcanoMeshGenerator : MonoBehaviour
{
    [Header("Grid Settings")]
    public int gridSize = 100;       // Resolution of the mesh (100x100 vertices)
    public float worldSize = 16f;    // Total width/depth (-8 to +8)

    [Header("Mountain & Crater Shape")]
    public float maxMountainHeight = 5f;
    public float mountainWidth = 3f; // sigma_m
    public float maxCraterDepth = 3.5f;
    public float craterWidth = 1f;   // sigma_c

    [Header("Animation Timing")]
    public float growthSpeed = 0.5f;
    public float craterDelay = 6f;   // Time in seconds when crater forms
    public float craterSpeed = 2f;
    public bool loopAnimation = true;
    public float loopDuration = 12f;

    private Mesh mesh;
    private Vector3[] vertices;
    private int[] triangles;
    private float elapsedTime = 0f;

    void Start()
    {
        mesh = new Mesh();
        GetComponent<MeshFilter>().mesh = mesh;
        CreateGrid();
    }

    void Update()
    {
        elapsedTime += Time.deltaTime;
        if (loopAnimation && elapsedTime > loopDuration)
        {
            elapsedTime = 0f;
        }

        UpdateVertices(elapsedTime);
    }

    // Builds the initial flat grid and triangles once
    void CreateGrid()
    {
        vertices = new Vector3[(gridSize + 1) * (gridSize + 1)];
        float halfSize = worldSize / 2f;
        float step = worldSize / gridSize;

        for (int i = 0, z = 0; z <= gridSize; z++)
        {
            for (int x = 0; x <= gridSize; x++, i++)
            {
                float posX = -halfSize + (x * step);
                float posZ = -halfSize + (z * step);
                vertices[i] = new Vector3(posX, 0f, posZ);
            }
        }

        triangles = new int[gridSize * gridSize * 6];
        for (int ti = 0, vi = 0, y = 0; y < gridSize; y++, vi++)
        {
            for (int x = 0; x < gridSize; x++, ti += 6, vi++)
            {
                triangles[ti] = vi;
                triangles[ti + 3] = triangles[ti + 2] = vi + 1;
                triangles[ti + 4] = triangles[ti + 1] = vi + gridSize + 1;
                triangles[ti + 5] = vi + gridSize + 2;
            }
        }

        mesh.vertices = vertices;
        mesh.triangles = triangles;
    }

    // Updates vertex heights every frame using the math formula
    void UpdateVertices(float t)
    {
        for (int i = 0; i < vertices.Length; i++)
        {
            float x = vertices[i].x;
            float z = vertices[i].z; // Note: Unity uses Y as vertical height
            vertices[i].y = CalculateHeight(x, z, t);
        }

        mesh.vertices = vertices;
        mesh.RecalculateNormals(); // Ensures lighting updates smoothly with the shape
    }

    // Core mathematical function: z(x, y, t)
    public float CalculateHeight(float x, float y, float t)
    {
        float rSquared = (x * x) + (y * y);

        // 1. Mountain growth: H(t)
        float h_t = maxMountainHeight * (1f - Mathf.Exp(-growthSpeed * t));
        float mountain = h_t * Mathf.Exp(-rSquared / (mountainWidth * mountainWidth));

        // 2. Delayed crater formation: C(t)
        float c_t = maxCraterDepth / (1f + Mathf.Exp(-craterSpeed * (t - craterDelay)));
        float crater = c_t * Mathf.Exp(-rSquared / (craterWidth * craterWidth));

        return mountain - crater;
    }
}
