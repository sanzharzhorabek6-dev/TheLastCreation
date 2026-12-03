using UnityEngine;

// Проверка попадания игрока в зону, заданную рамкой (frame).
// Начало координат рамки — уровень пола, size — габариты по X/Z и высота по Y.
public static class LevelZones
{
    public static bool InBox(Transform frame, Vector3 worldPoint, Vector3 size)
    {
        Vector3 local = frame.InverseTransformPoint(worldPoint);
        return Mathf.Abs(local.x) <= size.x * 0.5f
            && Mathf.Abs(local.z) <= size.z * 0.5f
            && local.y >= -0.3f && local.y <= size.y;
    }
}
