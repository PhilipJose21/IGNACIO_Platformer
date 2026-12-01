using UnityEngine;

// Only job: build a cube mesh, centered on its origin so it lines up with its AABB collider.
public static class CubeMeshBuilder
{
    public static Mesh Build(float width, float height, float depth)
    {
        Mesh mesh = new Mesh();

        float hw = width * 0.5f;
        float hh = height * 0.5f;
        float hd = depth * 0.5f;

        Vector3[] vertices = new Vector3[8]
        {
            new Vector3(-hw, -hh, -hd),
            new Vector3( hw, -hh, -hd),
            new Vector3( hw, -hh,  hd),
            new Vector3(-hw, -hh,  hd),

            new Vector3(-hw,  hh, -hd),
            new Vector3( hw,  hh, -hd),
            new Vector3( hw,  hh,  hd),
            new Vector3(-hw,  hh,  hd)
        };

        int[] triangles = new int[36]
        {
            0, 4, 1,  1, 4, 5,  // front
            2, 6, 3,  3, 6, 7,  // back
            0, 3, 4,  4, 3, 7,  // left
            1, 5, 2,  2, 5, 6,  // right
            0, 1, 3,  3, 1, 2,  // bottom
            4, 7, 5,  5, 7, 6   // top
        };

        Vector2[] uvs = new Vector2[8];
        for (int i = 0; i < 8; i++)
        {
            uvs[i] = new Vector2(vertices[i].x / width + 0.5f, vertices[i].z / depth + 0.5f);
        }

        mesh.vertices = vertices;
        mesh.triangles = triangles;
        mesh.uv = uvs;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }
}