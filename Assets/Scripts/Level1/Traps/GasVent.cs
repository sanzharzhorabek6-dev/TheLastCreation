using UnityEngine;

// Ядовитый газ из трещин: облако выпускается циклами (видно заранее, за секунду до опасности).
// Пока облако активно, игрок внутри зоны получает урон тиками.
public sealed class GasVent : MonoBehaviour
{
    public Vector3 zoneSize = new Vector3(8f, 4f, 5f);
    public ParticleSystem cloud;
    public float period = 7f;
    public float activeFrom = 3f;
    public float warnFrom = 2f;
    public float tickDamage = 7f;
    public float tickInterval = 0.6f;

    float timer;
    float lastTick = -10f;

    void Start()
    {
        timer = Random.Range(0f, period);
    }

    void Update()
    {
        timer = Mathf.Repeat(timer + Time.deltaTime, period);

        bool warning = timer >= warnFrom;
        bool active = timer >= activeFrom;
        var emission = cloud.emission;
        emission.enabled = warning;
        emission.rateOverTime = active ? 40f : 8f;

        PlayerHealth player = PlayerHealth.Current;
        if (!active || player == null || Time.time - lastTick < tickInterval) return;
        if (LevelZones.InBox(transform, player.transform.position, zoneSize))
        {
            lastTick = Time.time;
            player.TakeDamage(tickDamage, "Ядовитый газ");
        }
    }
}
