using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Плоский (flat) low-poly шейдинг: каждый треугольник получает собственные вершины,
// поэтому RecalculateNormals() даёт нормали граней без сглаживания.
public sealed class LowPolyMeshBuilder
{
    readonly List<Vector3> vertices = new List<Vector3>();
    readonly List<int> triangles = new List<int>();
    readonly System.Random rng;

    public LowPolyMeshBuilder(int seed)
    {
        rng = new System.Random(seed);
    }

    public bool IsEmpty => triangles.Count == 0;

    public float Range(float min, float max) => min + (float)rng.NextDouble() * (max - min);

    public float Jitter(float amount) => Range(-amount, amount);

    // Нормаль всегда смотрит от точки inside наружу, поэтому порядок обхода не важен.
    public void AddTriangle(Vector3 a, Vector3 b, Vector3 c, Vector3 inside)
    {
        Vector3 n = Vector3.Cross(b - a, c - a);
        if (n.sqrMagnitude < 1e-12f) return;
        if (Vector3.Dot(n, (a + b + c) / 3f - inside) < 0f)
        {
            (b, c) = (c, b);
        }
        int i = vertices.Count;
        vertices.Add(a);
        vertices.Add(b);
        vertices.Add(c);
        triangles.Add(i);
        triangles.Add(i + 1);
        triangles.Add(i + 2);
    }

    public void AddQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 inside)
    {
        AddTriangle(a, b, c, inside);
        AddTriangle(a, c, d, inside);
    }

    // Грань смотрит на target (внутрь полости), а не от него.
    public void AddTriangleToward(Vector3 a, Vector3 b, Vector3 c, Vector3 target)
    {
        Vector3 centroid = (a + b + c) / 3f;
        AddTriangle(a, b, c, 2f * centroid - target);
    }

    public void AddQuadToward(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 target)
    {
        AddTriangleToward(a, b, c, target);
        AddTriangleToward(a, c, d, target);
    }

    public void AddBox(Matrix4x4 m, Vector3 size, float jitter)
    {
        var p = new Vector3[8];
        Vector3 h = size * 0.5f;
        for (int i = 0; i < 8; i++)
        {
            float x = (i & 1) == 0 ? -1f : 1f;
            float y = (i & 2) == 0 ? -1f : 1f;
            float z = (i & 4) == 0 ? -1f : 1f;
            Vector3 local = new Vector3(x * h.x, y * h.y, z * h.z)
                + new Vector3(Jitter(jitter * size.x), Jitter(jitter * size.y), Jitter(jitter * size.z));
            p[i] = m.MultiplyPoint3x4(local);
        }
        Vector3 inside = m.MultiplyPoint3x4(Vector3.zero);
        AddQuad(p[1], p[3], p[7], p[5], inside);
        AddQuad(p[0], p[4], p[6], p[2], inside);
        AddQuad(p[2], p[6], p[7], p[3], inside);
        AddQuad(p[0], p[1], p[5], p[4], inside);
        AddQuad(p[4], p[5], p[7], p[6], inside);
        AddQuad(p[0], p[2], p[3], p[1], inside);
    }

    // Тело вращения: profile = (радиус, высота). Кольца с джиттером радиуса дают рубленые формы.
    public void AddLathe(Matrix4x4 m, IReadOnlyList<Vector2> profile, int segments, float jitter, bool capStart = true, bool capEnd = true)
    {
        int rings = profile.Count;
        var ring = new Vector3[rings, segments];
        for (int r = 0; r < rings; r++)
        {
            for (int s = 0; s < segments; s++)
            {
                float angle = s * Mathf.PI * 2f / segments;
                float radius = profile[r].x * (1f + Jitter(jitter));
                var local = new Vector3(Mathf.Cos(angle) * radius, profile[r].y, Mathf.Sin(angle) * radius);
                ring[r, s] = m.MultiplyPoint3x4(local);
            }
        }

        Vector3 inside = m.MultiplyPoint3x4(new Vector3(0f, (profile[0].y + profile[rings - 1].y) * 0.5f, 0f));
        for (int r = 0; r < rings - 1; r++)
        {
            for (int s = 0; s < segments; s++)
            {
                int s1 = (s + 1) % segments;
                AddQuad(ring[r, s], ring[r, s1], ring[r + 1, s1], ring[r + 1, s], inside);
            }
        }
        if (capStart) AddFan(m.MultiplyPoint3x4(new Vector3(0f, profile[0].y, 0f)), ring, 0, segments, inside);
        if (capEnd) AddFan(m.MultiplyPoint3x4(new Vector3(0f, profile[rings - 1].y, 0f)), ring, rings - 1, segments, inside);
    }

    void AddFan(Vector3 center, Vector3[,] ring, int row, int segments, Vector3 inside)
    {
        for (int s = 0; s < segments; s++)
        {
            AddTriangle(center, ring[row, s], ring[row, (s + 1) % segments], inside);
        }
    }

    // Камень единичного радиуса; форма задаётся матрицей (масштаб, поворот).
    public void AddRock(Matrix4x4 m, float jitter)
    {
        var profile = new Vector2[5];
        for (int i = 0; i <= 4; i++)
        {
            float t = Mathf.PI * i / 4f;
            profile[i] = new Vector2(Mathf.Sin(t), -Mathf.Cos(t));
        }
        AddLathe(m, profile, 7, jitter, false, false);
    }

    public void AddTorus(Matrix4x4 m, float radius, float tube, int major, int minor)
    {
        var v = new Vector3[major, minor];
        for (int i = 0; i < major; i++)
        {
            float u = i * Mathf.PI * 2f / major;
            for (int j = 0; j < minor; j++)
            {
                float w = j * Mathf.PI * 2f / minor;
                float rr = radius + tube * Mathf.Cos(w);
                v[i, j] = m.MultiplyPoint3x4(new Vector3(Mathf.Cos(u) * rr, tube * Mathf.Sin(w), Mathf.Sin(u) * rr));
            }
        }
        for (int i = 0; i < major; i++)
        {
            int i1 = (i + 1) % major;
            float um = (i + 0.5f) * Mathf.PI * 2f / major;
            Vector3 core = m.MultiplyPoint3x4(new Vector3(Mathf.Cos(um) * radius, 0f, Mathf.Sin(um) * radius));
            for (int j = 0; j < minor; j++)
            {
                int j1 = (j + 1) % minor;
                AddQuad(v[i, j], v[i1, j], v[i1, j1], v[i, j1], core);
            }
        }
    }

    public Mesh ToMesh(string name)
    {
        var mesh = new Mesh { name = name };
        mesh.indexFormat = vertices.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
        mesh.SetVertices(vertices);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }
}

// Пресеты low-poly геометрии поверх LowPolyMeshBuilder.
public static class LowPolyMeshGenerator
{
    public static Matrix4x4 Place(Vector3 pos, Vector3 eulerDeg)
    {
        return Matrix4x4.TRS(pos, Quaternion.Euler(eulerDeg), Vector3.one);
    }

    public static Matrix4x4 Place(Vector3 pos, Vector3 eulerDeg, Vector3 scale)
    {
        return Matrix4x4.TRS(pos, Quaternion.Euler(eulerDeg), scale);
    }

    public static void AddFloorSlab(LowPolyMeshBuilder b, Vector3 center, float size, float thickness, float yaw)
    {
        b.AddBox(Place(center, new Vector3(0f, yaw, 0f)), new Vector3(size, thickness, size), 0.05f);
    }

    public static void AddColumn(LowPolyMeshBuilder b, Vector3 basePos, float height, float radius, float yaw)
    {
        Vector3 euler = new Vector3(0f, yaw, 0f);
        b.AddLathe(Place(basePos, euler), new[]
        {
            new Vector2(radius * 1.45f, 0f),
            new Vector2(radius * 1.45f, 0.35f),
            new Vector2(radius * 1.2f, 0.45f),
            new Vector2(radius, 0.55f),
            new Vector2(radius, height * 0.93f),
            new Vector2(radius * 1.12f, height * 0.96f),
            new Vector2(radius * 0.8f, height)
        }, 7, 0.1f);
        b.AddBox(Place(basePos + Vector3.up * (height + 0.12f), euler), new Vector3(radius * 3f, 0.28f, radius * 3f), 0.05f);
    }

    // Полуарка из клиньев-блоков; центр — точка опоры, yaw поворачивает плоскость арки.
    public static void AddArch(LowPolyMeshBuilder b, Vector3 center, float radius, float yaw)
    {
        const int blocks = 9;
        Matrix4x4 m = Place(center, new Vector3(0f, yaw, 0f));
        for (int i = 0; i < blocks; i++)
        {
            float a0 = Mathf.PI * i / blocks;
            float a1 = Mathf.PI * (i + 1) / blocks;
            float mid = (a0 + a1) * 0.5f;
            var pos = new Vector3(Mathf.Cos(mid) * radius, Mathf.Sin(mid) * radius, 0f);
            Matrix4x4 block = m * Matrix4x4.TRS(pos, Quaternion.Euler(0f, 0f, mid * Mathf.Rad2Deg), Vector3.one);
            b.AddBox(block, new Vector3(0.9f, radius * (a1 - a0) * 1.08f, 1.2f), 0.04f);
        }
    }

    public static void AddAltar(LowPolyMeshBuilder b, Vector3 center)
    {
        b.AddLathe(Place(center, Vector3.zero), new[]
        {
            new Vector2(2.4f, 0f),
            new Vector2(2.4f, 0.45f),
            new Vector2(2.0f, 0.5f),
            new Vector2(1.8f, 0.6f),
            new Vector2(1.7f, 1.5f),
            new Vector2(1.9f, 1.6f),
            new Vector2(1.9f, 1.7f),
            new Vector2(1.55f, 1.85f)
        }, 8, 0.03f);
    }

    public static void AddStalactite(LowPolyMeshBuilder b, Vector3 ceilingPos, float length, float radius)
    {
        b.AddLathe(Place(ceilingPos, Vector3.zero), new[]
        {
            new Vector2(radius, 0f),
            new Vector2(radius * 0.6f, -length * 0.45f),
            new Vector2(radius * 0.2f, -length * 0.85f),
            new Vector2(0f, -length)
        }, 6, 0.2f, true, false);
    }

    public static void AddRubble(LowPolyMeshBuilder b, Vector3 pos, float radius)
    {
        Vector3 scale = new Vector3(b.Range(0.8f, 1.2f), b.Range(0.45f, 0.8f), b.Range(0.8f, 1.2f)) * radius;
        b.AddRock(Place(pos, new Vector3(b.Range(-15f, 15f), b.Range(0f, 360f), b.Range(-15f, 15f)), scale), 0.25f);
    }

    // Чаша факела у стены; bowlBase — основание чаши, кронштейн крепится к колонне.
    public static void AddTorch(LowPolyMeshBuilder b, Vector3 bowlBase)
    {
        float side = Mathf.Sign(bowlBase.x);
        b.AddLathe(Place(bowlBase, Vector3.zero), new[]
        {
            new Vector2(0.12f, 0f),
            new Vector2(0.26f, 0.22f),
            new Vector2(0.32f, 0.32f)
        }, 8, 0.06f);
        b.AddBox(Place(new Vector3(bowlBase.x + side * 0.25f, bowlBase.y - 0.2f, bowlBase.z), Vector3.zero),
            new Vector3(0.5f, 0.12f, 0.12f), 0.05f);
    }

    public static void AddCrystal(LowPolyMeshBuilder b, Matrix4x4 m, float radius, float height)
    {
        b.AddLathe(m, new[]
        {
            new Vector2(0f, -height * 0.5f),
            new Vector2(radius * 0.8f, -height * 0.15f),
            new Vector2(radius, height * 0.2f),
            new Vector2(radius * 0.85f, height * 0.42f),
            new Vector2(0f, height * 0.5f)
        }, 6, 0.06f, false, false);
    }

    public static void AddCrystalCluster(LowPolyMeshBuilder b, Vector3 pos, float scale)
    {
        for (int i = 0; i < 4; i++)
        {
            Vector3 offset = new Vector3(b.Range(-0.6f, 0.6f), 0f, b.Range(-0.6f, 0.6f)) * scale;
            float h = b.Range(1.6f, 3.2f) * scale;
            Vector3 center = pos + offset + Vector3.up * (h * 0.5f);
            AddCrystal(b, Place(center, new Vector3(b.Range(-12f, 12f), b.Range(0f, 360f), b.Range(-12f, 12f))), 0.28f * scale, h);
        }
    }

    // Ядро артефакта: двойная пирамида, вытянутая по Y.
    public static void AddArtifactCore(LowPolyMeshBuilder b)
    {
        b.AddLathe(Matrix4x4.identity, new[]
        {
            new Vector2(0f, -1.1f),
            new Vector2(0.42f, -0.45f),
            new Vector2(0.5f, 0f),
            new Vector2(0.42f, 0.5f),
            new Vector2(0f, 1.15f)
        }, 8, 0.03f, false, false);
    }

    public static void AddShardRing(LowPolyMeshBuilder b, float radius, int count)
    {
        for (int i = 0; i < count; i++)
        {
            float a = i * Mathf.PI * 2f / count;
            var pos = new Vector3(Mathf.Cos(a) * radius, Mathf.Sin(i * 1.7f) * 0.35f, Mathf.Sin(a) * radius);
            var euler = new Vector3(b.Range(-25f, 25f), b.Range(0f, 360f), b.Range(-25f, 25f));
            AddCrystal(b, Place(pos, euler, Vector3.one * b.Range(0.8f, 1.15f)), 0.13f, 0.7f);
        }
    }

    // Силуэт Хранителя: тёмный каменный голем, стоит у задней стены.
    public static void AddGuardian(LowPolyMeshBuilder b, Vector3 pos)
    {
        b.AddLathe(Place(pos, Vector3.zero), new[]
        {
            new Vector2(2.4f, 0f),
            new Vector2(2.7f, 1.2f),
            new Vector2(2.5f, 2.6f),
            new Vector2(2.0f, 4.2f),
            new Vector2(1.6f, 5.4f),
            new Vector2(1.2f, 5.9f)
        }, 8, 0.12f);
        b.AddRock(Place(pos + new Vector3(0f, 6.55f, 0f), new Vector3(0f, 0f, 4f), new Vector3(0.95f, 1.05f, 0.9f)), 0.15f);
        for (int side = -1; side <= 1; side += 2)
        {
            float sx = side;
            b.AddBox(Place(pos + new Vector3(sx * 2.1f, 5.2f, 0f), Vector3.zero), new Vector3(1.5f, 1.1f, 1.5f), 0.08f);
            b.AddBox(Place(pos + new Vector3(sx * 3.1f, 2.4f, -0.4f), new Vector3(0f, 0f, sx * -6f)), new Vector3(1.1f, 4.6f, 1.2f), 0.08f);
            b.AddBox(Place(pos + new Vector3(sx * 1.2f, 0.9f, 0.2f), Vector3.zero), new Vector3(1.1f, 1.8f, 1.4f), 0.05f);
            b.AddRock(Place(pos + new Vector3(sx * 3.2f, 0.2f, -0.6f), Vector3.zero, Vector3.one * 0.6f), 0.2f);
        }
    }

    // Два тусклых глаза; их эмиссия пульсирует в MainMenuAtmosphere.
    public static void AddGuardianEyes(LowPolyMeshBuilder b, Vector3 pos)
    {
        for (int side = -1; side <= 1; side += 2)
        {
            b.AddRock(Place(pos + new Vector3(side * 0.42f, 6.85f, -0.85f), Vector3.zero, Vector3.one * 0.17f), 0.05f);
        }
    }
}
