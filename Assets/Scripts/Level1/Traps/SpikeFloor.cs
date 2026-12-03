using UnityEngine;

// Пол с шипами: шипы периодически выдвигаются, перед этим дрожат; урон при стоянии в зоне.
public sealed class SpikeFloor : MonoBehaviour
{
    public Vector3 zoneSize = new Vector3(4f, 2f, 4f);
    public Transform[] spikes;
    public float period = 2.6f;
    public float upTime = 1.1f;
    public float riseHeight = 0.75f;
    public float damage = 25f;

    float offset;
    float raise;
    float lastHitTime = -10f;

    void Start()
    {
        offset = Random.Range(0f, period);
    }

    void Update()
    {
        float cycle = Mathf.Repeat(Time.time + offset, period);
        bool up = cycle < upTime;
        bool shaking = !up && cycle > period - 0.5f;
        float target = up ? 1f : 0f;
        raise = Mathf.MoveTowards(raise, target, Time.deltaTime * 4f);

        float shake = shaking ? Mathf.Sin(Time.time * 60f) * 0.02f : 0f;
        for (int i = 0; i < spikes.Length; i++)
        {
            Vector3 p = spikes[i].localPosition;
            p.y = Mathf.Lerp(-riseHeight, 0f, raise) + shake;
            spikes[i].localPosition = p;
        }

        PlayerHealth player = PlayerHealth.Current;
        if (player == null || raise < 0.6f) return;
        if (Time.time - lastHitTime < 0.6f) return;
        if (LevelZones.InBox(transform, player.transform.position, zoneSize))
        {
            lastHitTime = Time.time;
            player.TakeDamage(damage, "Шипы");
        }
    }
}
