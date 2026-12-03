using UnityEngine;

// Магическая ловушка: светящиеся руны на полу. Когда игрок подходит, руны заряжаются
// (видимое предупреждение), затем вспыхивает круг урона. Есть время уйти из круга.
public sealed class RuneTrap : MonoBehaviour
{
    enum Phase { Idle, Charging, Burst, Cooldown }

    public float activateRadius = 3f;
    public float burstRadius = 2.2f;
    public float chargeTime = 1.4f;
    public float burstTime = 0.4f;
    public float cooldown = 3f;
    public float damage = 30f;
    public Renderer runeRenderer;
    public Light glow;
    public Transform burstRing;

    Phase phase;
    float timer;
    bool burstDone;
    MaterialPropertyBlock block;

    void Awake()
    {
        block = new MaterialPropertyBlock();
    }

    void Start()
    {
        if (burstRing != null) burstRing.gameObject.SetActive(false);
    }

    void Update()
    {
        PlayerHealth player = PlayerHealth.Current;
        timer += Time.deltaTime;

        switch (phase)
        {
            case Phase.Idle:
                if (player != null && FlatDistance(player.transform.position) < activateRadius) Go(Phase.Charging);
                break;

            case Phase.Charging:
            {
                float k = Mathf.Clamp01(timer / chargeTime);
                SetGlow(0.4f + k * 2.2f, 0.4f + k);
                if (timer >= chargeTime)
                {
                    burstDone = false;
                    Go(Phase.Burst);
                    if (burstRing != null) burstRing.gameObject.SetActive(true);
                }
                break;
            }

            case Phase.Burst:
            {
                float k = Mathf.Clamp01(timer / burstTime);
                if (burstRing != null) burstRing.localScale = Vector3.one * Mathf.Lerp(0.2f, burstRadius, k);
                if (!burstDone && player != null && FlatDistance(player.transform.position) < burstRadius)
                {
                    burstDone = true;
                    player.TakeDamage(damage, "Магический взрыв");
                }
                if (timer >= burstTime)
                {
                    if (burstRing != null) burstRing.gameObject.SetActive(false);
                    Go(Phase.Cooldown);
                }
                break;
            }

            case Phase.Cooldown:
                SetGlow(0.4f, 0.4f);
                if (timer >= cooldown) Go(Phase.Idle);
                break;
        }
    }

    void Go(Phase next)
    {
        phase = next;
        timer = 0f;
    }

    float FlatDistance(Vector3 worldPoint)
    {
        Vector3 d = worldPoint - transform.position;
        d.y = 0f;
        return d.magnitude;
    }

    void SetGlow(float emission, float light)
    {
        if (runeRenderer != null)
        {
            runeRenderer.GetPropertyBlock(block);
            block.SetColor("_EmissionColor", new Color(0.25f, 0.95f, 1f) * emission);
            runeRenderer.SetPropertyBlock(block);
        }
        if (glow != null) glow.intensity = light * 1.5f;
    }
}
