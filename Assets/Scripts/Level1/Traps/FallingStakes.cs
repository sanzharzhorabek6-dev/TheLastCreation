using UnityEngine;

// Падающие колья: при входе игрока в зону — предупреждение, падение, урон при попадании,
// затем медленный подъём обратно.
public sealed class FallingStakes : MonoBehaviour
{
    enum Phase { Idle, Warning, Falling, Rest, Rising }

    public Vector3 zoneSize = new Vector3(4f, 3f, 4f);
    public Transform[] stakes;
    public float fallDistance = 4f;
    public float stakeRadius = 0.5f;
    public float damage = 35f;

    Phase phase;
    float timer;
    float[] topY;
    float lastHitTime = -10f;

    void Start()
    {
        topY = new float[stakes.Length];
        for (int i = 0; i < stakes.Length; i++) topY[i] = stakes[i].localPosition.y;
    }

    void Update()
    {
        PlayerHealth player = PlayerHealth.Current;
        Vector3 playerPos = player != null ? player.transform.position : Vector3.positiveInfinity;
        timer += Time.deltaTime;

        switch (phase)
        {
            case Phase.Idle:
                if (player != null && LevelZones.InBox(transform, playerPos, zoneSize)) Go(Phase.Warning);
                break;

            case Phase.Warning:
                if (timer > 0.9f) Go(Phase.Falling);
                break;

            case Phase.Falling:
            {
                float k = Mathf.Clamp01(timer / 0.3f);
                SetDrop(k * k);
                if (k >= 1f)
                {
                    CheckHit(player);
                    Go(Phase.Rest);
                }
                break;
            }

            case Phase.Rest:
                if (timer > 2.2f) Go(Phase.Rising);
                break;

            case Phase.Rising:
            {
                float k = Mathf.Clamp01(timer / 1.5f);
                SetDrop(1f - k);
                if (k >= 1f) Go(Phase.Idle);
                break;
            }
        }
    }

    void Go(Phase next)
    {
        phase = next;
        timer = 0f;
    }

    // drop: 0 — колья наверху, 1 — опущены до пола.
    void SetDrop(float drop)
    {
        for (int i = 0; i < stakes.Length; i++)
        {
            Vector3 p = stakes[i].localPosition;
            p.y = topY[i] - fallDistance * drop;
            stakes[i].localPosition = p;
        }
    }

    void CheckHit(PlayerHealth player)
    {
        if (player == null || Time.time - lastHitTime < 0.5f) return;
        Vector3 pp = player.transform.position;
        for (int i = 0; i < stakes.Length; i++)
        {
            Vector3 pivot = stakes[i].position;
            float dx = pp.x - pivot.x;
            float dz = pp.z - pivot.z;
            bool near = dx * dx + dz * dz < stakeRadius * stakeRadius;
            bool inBody = pp.y < pivot.y && pp.y + 1.2f > pivot.y - 2.5f;
            if (near && inBody)
            {
                lastHitTime = Time.time;
                player.TakeDamage(damage, "Падающий кол");
                return;
            }
        }
    }
}
