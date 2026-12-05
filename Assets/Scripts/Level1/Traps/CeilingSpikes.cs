using UnityEngine;

// Шипы на потолке: когда игрок входит в радиус — падают с физикой, наносят урон,
// затем плавно исчезают. Достаточно повесить скрипт на объект шипа.
public sealed class CeilingSpikes : MonoBehaviour
{
    [Header("Триггер")]
    public float triggerRadius = 3f;   // радиус (по горизонтали), при входе игрока шипы падают
    public LayerMask playerLayer = ~0; // необязательно: если пусто — используется PlayerHealth.Current

    [Header("Урон")]
    public float damage = 10f;
    public float hitRadius = 1.2f;     // радиус поражения при падении

    [Header("Исчезновение")]
    public float lifetimeAfterFall = 2.5f; // сколько лежать после падения
    public float fadeDuration = 1.5f;      // длительность плавного исчезновения

    enum State { Waiting, Falling, Resting, Fading }

    State state = State.Waiting;
    Rigidbody body;
    Vector3 startScale;
    float stateTime;

    void Awake()
    {
        startScale = transform.localScale;

        // Автонастройка: физика нужна только в момент падения.
        body = GetComponent<Rigidbody>();
        if (body == null) body = gameObject.AddComponent<Rigidbody>();
        body.isKinematic = true;
        body.useGravity = false;

        // Коллайдер, чтобы шипы честно упали на пол, а не провалились.
        if (GetComponent<Collider>() == null)
            gameObject.AddComponent<BoxCollider>();
    }

    void Update()
    {
        stateTime += Time.deltaTime;

        switch (state)
        {
            case State.Waiting:
                CheckPlayer();
                break;

            case State.Falling:
                CheckPlayerHit();
                // Упали (скорость ~0 после разгона) — лежим и ждем.
                if (stateTime > 0.5f && body.velocity.sqrMagnitude < 0.05f)
                {
                    body.isKinematic = true;
                    SetState(State.Resting);
                }
                // Страховка: если застряли/в свободном падении — всё равно начнем исчезать.
                if (stateTime > 6f) SetState(State.Resting);
                break;

            case State.Resting:
                if (stateTime > lifetimeAfterFall) SetState(State.Fading);
                break;

            case State.Fading:
                float t = Mathf.Clamp01(stateTime / fadeDuration);
                transform.localScale = Vector3.Lerp(startScale, Vector3.zero, t);
                if (t >= 1f) Destroy(gameObject);
                break;
        }
    }

    void CheckPlayer()
    {
        PlayerHealth player = PlayerHealth.Current;
        if (player == null) return;

        Vector3 d = player.transform.position - transform.position;
        d.y = 0f; // радиус только по горизонтали
        if (d.sqrMagnitude <= triggerRadius * triggerRadius)
        {
            body.isKinematic = false;
            body.useGravity = true;
            SetState(State.Falling);
        }
    }

    void CheckPlayerHit()
    {
        PlayerHealth player = PlayerHealth.Current;
        if (player == null) return;

        // Шипы падают вертикально — проверяем, оказался ли игрок под ними.
        Vector3 d = player.transform.position - transform.position;
        if (Mathf.Abs(d.x) > hitRadius || Mathf.Abs(d.z) > hitRadius) return;
        if (d.y > hitRadius) return; // игрок выше шипов — не задело

        player.TakeDamage(damage, "Падающие шипы");
        SetState(State.Resting); // урон один раз
    }

    void SetState(State s)
    {
        state = s;
        stateTime = 0f;
    }
}
