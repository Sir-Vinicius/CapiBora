using UnityEngine;

public class VisionConeMesh : MonoBehaviour
{
    private Enemy enemy;

    private float visionAngle;
    private int visionRange;

    public int segments = 40;

    private Mesh mesh;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        enemy = GetComponentInParent<Enemy>();
        visionAngle = enemy.visionAngle;
        visionRange = enemy.visionRange;

        mesh = new Mesh();
        mesh.name = "Vision Cone";

        GetComponent<MeshFilter>().mesh = mesh;

        GenerateMesh();
    }

    void GenerateMesh()
    {
        Vector3[] vertices = new Vector3[segments + 2];
        int[] triangles = new int[segments * 3];

        vertices[0] = Vector3.zero;

        float halfAngle = visionAngle / 2f;

        for (int i = 0; i <= segments; i++)
        {
            float angle = -halfAngle +
                (visionAngle / segments) * i;

            float rad = angle * Mathf.Deg2Rad;

            vertices[i + 1] = new Vector3(
                Mathf.Sin(rad) * visionRange,
                0,
                Mathf.Cos(rad) * visionRange
            );
        }

        for (int i = 0; i < segments; i++)
        {
            int index = i * 3;

            triangles[index] = 0;
            triangles[index + 1] = i + 1;
            triangles[index + 2] = i + 2;
        }

        mesh.vertices = vertices;
        mesh.triangles = triangles;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
    }
}

