using UnityEngine;

// Выборка сечений трубы для проверки, лежит ли точка внутри неё.
// Используется, чтобы в местах соединения путей убрать стены одной трубы внутри другой:
// так получается настоящий проход, а не пересекающиеся поверхности.
public sealed class TubeSamples
{
    readonly Vector3[] centers;
    readonly Vector3[] rights;
    readonly float[] halfWidths;
    readonly float[] ceilings;

    public TubeSamples(CaveSpline route, float step)
    {
        int n = Mathf.RoundToInt(route.MaxU / step) + 1;
        centers = new Vector3[n];
        rights = new Vector3[n];
        halfWidths = new float[n];
        ceilings = new float[n];
        for (int i = 0; i < n; i++)
        {
            float u = Mathf.Min(i * step, route.MaxU);
            centers[i] = route.Point(u);
            rights[i] = route.Right(u);
            halfWidths[i] = route.HalfWidth(u);
            ceilings[i] = route.Ceiling(u);
        }
    }

    public bool Contains(Vector3 p)
    {
        int best = 0;
        float bestDistance = float.MaxValue;
        for (int i = 0; i < centers.Length; i++)
        {
            float d = (p - centers[i]).sqrMagnitude;
            if (d < bestDistance)
            {
                bestDistance = d;
                best = i;
            }
        }

        Vector3 offset = p - centers[best];
        float across = Vector3.Dot(offset, rights[best]);
        float height = offset.y;
        return Mathf.Abs(across) < halfWidths[best] * 0.99f
            && height > -0.35f
            && height < ceilings[best] * 0.99f;
    }

    public static bool InsideAny(Vector3 p, TubeSamples[] tubes)
    {
        if (tubes == null) return false;
        foreach (TubeSamples t in tubes)
        {
            if (t.Contains(p)) return true;
        }
        return false;
    }
}
