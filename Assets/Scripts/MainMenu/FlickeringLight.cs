using UnityEngine;

[RequireComponent(typeof(Light))]
public sealed class FlickeringLight : MonoBehaviour
{
    public float baseIntensity = 2.2f;
    [Range(0f, 1f)] public float amount = 0.3f;
    public float speed = 5f;

    Light source;
    float seed;

    void Awake()
    {
        source = GetComponent<Light>();
        seed = Random.value * 100f;
    }

    void Update()
    {
        float n = Mathf.PerlinNoise(seed, Time.time * speed);
        float n2 = Mathf.PerlinNoise(seed + 37f, Time.time * speed * 2.3f);
        float k = 1f + (n * 0.6f + n2 * 0.4f - 0.5f) * 2f * amount;
        source.intensity = baseIntensity * k;
    }
}
