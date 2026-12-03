using UnityEngine;

// Двигающиеся стены: две плиты с обеих сторон коридора сходятся и расходятся.
// В закрытом положении остаётся узкий проход, в который нужно проскользнуть вовремя.
public sealed class SlidingWalls : MonoBehaviour
{
    public Transform plateLeft;
    public Transform plateRight;
    public float corridorHalfWidth = 2f;
    public float openCenter = 1.7f;
    public float closedCenter = 0.9f;
    public float period = 3.2f;
    public Vector3 plateSize = new Vector3(0.6f, 2.6f, 3f);
    public float damage = 40f;

    float lastHitTime = -10f;

    void Update()
    {
        float travel = (Mathf.Sin(Time.time * Mathf.PI * 2f / period) + 1f) * 0.5f;
        float center = Mathf.Lerp(openCenter, closedCenter, travel);
        plateLeft.localPosition = new Vector3(-center, 0f, 0f);
        plateRight.localPosition = new Vector3(center, 0f, 0f);

        PlayerHealth player = PlayerHealth.Current;
        if (player == null || Time.time - lastHitTime < 0.6f) return;

        Vector3 local = transform.InverseTransformPoint(player.transform.position);
        bool insideCorridor = Mathf.Abs(local.z) <= plateSize.z * 0.5f && local.y >= -0.3f && local.y <= 2.2f;
        if (!insideCorridor) return;

        bool hitLeft = Mathf.Abs(local.x + center) <= plateSize.x * 0.5f + 0.3f;
        bool hitRight = Mathf.Abs(local.x - center) <= plateSize.x * 0.5f + 0.3f;
        if (hitLeft || hitRight)
        {
            lastHitTime = Time.time;
            player.TakeDamage(damage, "Раздавило стенами");
        }
    }
}
