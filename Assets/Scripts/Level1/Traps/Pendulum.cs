using UnityEngine;

// Маятник под потолком: лезвие качается поперёк коридора. Нижняя точка проходит на уровне
// головы, поэтому от него можно уйти, присев в нужный момент.
public sealed class Pendulum : MonoBehaviour
{
    public Transform pivot;
    public Transform blade;
    public float amplitude = 40f;
    public float speed = 1.4f;
    public float bladeRadius = 0.7f;
    public float damage = 45f;

    float lastHitTime = -10f;

    void Update()
    {
        float angle = Mathf.Sin(Time.time * speed) * amplitude;
        pivot.localRotation = Quaternion.Euler(0f, 0f, angle);

        PlayerHealth player = PlayerHealth.Current;
        if (player == null || Time.time - lastHitTime < 0.8f) return;

        Vector3 b = blade.position;
        Vector3 feet = player.transform.position;
        CharacterController cc = player.GetComponent<CharacterController>();
        float top = feet.y + (cc != null ? cc.height : 1.8f);

        Vector3 flat = new Vector3(b.x - feet.x, 0f, b.z - feet.z);
        bool closeHorizontally = flat.magnitude < bladeRadius + 0.4f;
        bool atBodyHeight = b.y > feet.y && b.y - bladeRadius < top;
        if (closeHorizontally && atBodyHeight)
        {
            lastHitTime = Time.time;
            player.TakeDamage(damage, "Маятник");
        }
    }
}
