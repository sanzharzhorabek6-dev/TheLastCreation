using System.Collections.Generic;
using UnityEngine;

namespace FourSeals
{
    /// <summary>Строит меш кольца (плоский "бублик" с толщиной). Лицевая сторона смотрит в -Z (на камеру).</summary>
    public static class RingMeshBuilder
    {
        public static Mesh Create(float innerRadius, float outerRadius, float thickness, int segments = 96)
        {
            var v = new List<Vector3>();
            var n = new List<Vector3>();
            var uv = new List<Vector2>();
            var t = new List<int>();
            float hz = thickness * 0.5f;

            for (int i = 0; i < segments; i++)
            {
                float a0 = 2f * Mathf.PI * i / segments;
                float a1 = 2f * Mathf.PI * (i + 1) / segments;
                Vector3 d0 = new Vector3(Mathf.Cos(a0), Mathf.Sin(a0), 0f);
                Vector3 d1 = new Vector3(Mathf.Cos(a1), Mathf.Sin(a1), 0f);
                Vector3 zf = new Vector3(0, 0, -hz);
                Vector3 zb = new Vector3(0, 0, hz);

                // лицевая и задняя стороны
                Quad(v, n, uv, t, d0 * innerRadius + zf, d0 * outerRadius + zf, d1 * outerRadius + zf, d1 * innerRadius + zf,
                     Vector3.back, Vector3.back, Vector3.back, Vector3.back);
                Quad(v, n, uv, t, d0 * innerRadius + zb, d0 * outerRadius + zb, d1 * outerRadius + zb, d1 * innerRadius + zb,
                     Vector3.forward, Vector3.forward, Vector3.forward, Vector3.forward);
                // внешняя стенка
                Quad(v, n, uv, t, d0 * outerRadius + zf, d0 * outerRadius + zb, d1 * outerRadius + zb, d1 * outerRadius + zf,
                     d0, d0, d1, d1);
                // внутренняя стенка
                Quad(v, n, uv, t, d0 * innerRadius + zf, d0 * innerRadius + zb, d1 * innerRadius + zb, d1 * innerRadius + zf,
                     -d0, -d0, -d1, -d1);
            }

            Mesh mesh = new Mesh();
            mesh.name = "RingMesh";
            mesh.SetVertices(v);
            mesh.SetNormals(n);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(t, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        static void Quad(List<Vector3> v, List<Vector3> n, List<Vector2> uv, List<int> t,
                         Vector3 a, Vector3 b, Vector3 c, Vector3 d,
                         Vector3 na, Vector3 nb, Vector3 nc, Vector3 nd)
        {
            int i = v.Count;
            v.Add(a); v.Add(b); v.Add(c); v.Add(d);
            n.Add(na); n.Add(nb); n.Add(nc); n.Add(nd);
            uv.Add(new Vector2(a.x, a.y) * 0.25f); uv.Add(new Vector2(b.x, b.y) * 0.25f);
            uv.Add(new Vector2(c.x, c.y) * 0.25f); uv.Add(new Vector2(d.x, d.y) * 0.25f);

            // Порядок вершин подбираем так, чтобы грань смотрела в сторону нужной нормали.
            Vector3 face = Vector3.Cross(b - a, c - a);
            if (Vector3.Dot(face, na + nb + nc + nd) >= 0f)
            { t.Add(i); t.Add(i + 1); t.Add(i + 2); t.Add(i); t.Add(i + 2); t.Add(i + 3); }
            else
            { t.Add(i); t.Add(i + 2); t.Add(i + 1); t.Add(i); t.Add(i + 3); t.Add(i + 2); }
        }
    }
}
