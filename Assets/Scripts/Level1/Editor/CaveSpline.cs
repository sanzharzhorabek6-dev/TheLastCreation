using UnityEngine;

// Путь пещеры: сплайн Catmull-Rom через опорные точки с полушириной и высотой потолка.
// Параметр u — от 0 до последней точки; целая часть — номер опорной точки.
public sealed class CaveSpline
{
    readonly Vector3[] points;
    readonly float[] halfWidth;
    readonly float[] ceiling;

    public CaveSpline(Vector3[] points, float[] halfWidth, float[] ceiling)
    {
        this.points = points;
        this.halfWidth = halfWidth;
        this.ceiling = ceiling;
    }

    public float MaxU => points.Length - 1;

    public Vector3 Start => points[0];

    public Vector3 Point(float u)
    {
        u = Mathf.Clamp(u, 0f, MaxU);
        int i = Mathf.Min(Mathf.FloorToInt(u), points.Length - 2);
        float t = u - i;
        Vector3 p0 = points[Mathf.Max(i - 1, 0)];
        Vector3 p1 = points[i];
        Vector3 p2 = points[i + 1];
        Vector3 p3 = points[Mathf.Min(i + 2, points.Length - 1)];
        return 0.5f * (2f * p1 + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t * t + (-p0 + 3f * p1 - 3f * p2 + p3) * t * t * t);
    }

    public Vector3 Tangent(float u)
    {
        u = Mathf.Clamp(u, 0f, MaxU);
        int i = Mathf.Min(Mathf.FloorToInt(u), points.Length - 2);
        float t = u - i;
        Vector3 p0 = points[Mathf.Max(i - 1, 0)];
        Vector3 p1 = points[i];
        Vector3 p2 = points[i + 1];
        Vector3 p3 = points[Mathf.Min(i + 2, points.Length - 1)];
        Vector3 d = 0.5f * ((-p0 + p2) + 2f * (2f * p0 - 5f * p1 + 4f * p2 - p3) * t + 3f * (-p0 + 3f * p1 - 3f * p2 + p3) * t * t);
        return d.sqrMagnitude < 1e-6f ? Vector3.forward : d.normalized;
    }

    public Vector3 Right(float u)
    {
        return Vector3.Cross(Vector3.up, Tangent(u)).normalized;
    }

    public float HalfWidth(float u)
    {
        return Interp(halfWidth, u);
    }

    public float Ceiling(float u)
    {
        return Interp(ceiling, u);
    }

    // Точка на сечении без шума: theta < 0 — пол, theta >= 0 — стены и потолок.
    public Vector3 CrossSection(float u, float theta)
    {
        float cs = Mathf.Cos(theta);
        float sn = Mathf.Sin(theta);
        float x = HalfWidth(u) * Sgn(cs) * Mathf.Pow(Mathf.Abs(cs), 0.6f);
        float y = sn >= 0f ? Ceiling(u) * Mathf.Pow(sn, 0.5f) : 0f;
        return Point(u) + Right(u) * x + Vector3.up * y;
    }

    public static float Sgn(float v)
    {
        return v < 0f ? -1f : 1f;
    }

    float Interp(float[] values, float u)
    {
        u = Mathf.Clamp(u, 0f, MaxU);
        int i = Mathf.Min(Mathf.FloorToInt(u), values.Length - 2);
        return Mathf.Lerp(values[i], values[i + 1], u - i);
    }
}
