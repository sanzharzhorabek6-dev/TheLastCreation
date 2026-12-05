using UnityEngine;

// Падающий пол: после того как игрок наступил — лёгкое дрожание (fallDelay),
// затем плита физически падает (Rigidbody + convex MeshCollider) и скрывается
// (или возвращается на место, если включён respawn).
public sealed class FallingFloor : MonoBehaviour
{
    enum Phase { Idle, Warning, Falling, Waiting, Respawn }

    [Header("Срабатывание")]
    public string playerTag = "Player";
    public float triggerCheckSize = 0.25f; // размер коробки прямо над плитой

    [Header("Падение")]
    public float fallDelay = 0.3f;
    public bool shakeBeforeFall = true;
    public float shakeIntensity = 0.05f;
    public float gravityMultiplier = 1f;

    [Header("После падения")]
    public float destroyDelay = 3f;   // используется, только если respawn = false
    public bool respawn = true;       // плита возвращается на место через respawnDelay
    public float respawnDelay = 5f;

    Phase phase;
    float timer;
    Rigidbody rb;
    MeshCollider meshCollider;
    Vector3 startPos;
    Quaternion startRot;
    bool eventTriggered;

    void Awake()
    {
        startPos = transform.position;
        startRot = transform.rotation;

        rb = GetComponent<Rigidbody>();
        if (rb == null) rb = gameObject.AddComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;

        meshCollider = GetComponent<MeshCollider>();
    }

    // Двойная проверка №1: события физики (триггер сверху или столкновение с MeshCollider).
    void OnTriggerEnter(Collider other) { TryTrigger(other.CompareTag(playerTag)); }
    void OnTriggerStay(Collider other) { TryTrigger(other.CompareTag(playerTag)); }
    void OnCollisionEnter(Collision collision) { TryTrigger(collision.collider.CompareTag(playerTag)); }

    void TryTrigger(bool isPlayer)
    {
        if (phase == Phase.Idle && isPlayer) eventTriggered = true;
    }

    void Update()
    {
        timer += Time.deltaTime;

        switch (phase)
        {
            case Phase.Idle:
            {
                // Двойная проверка №2: коробка прямо над верхней гранью плиты.
                // Работает, даже если на объекте только не-триггерный MeshCollider.
                if (!eventTriggered)
                {
                    Bounds b = PlatteBounds();
                    Vector3 half = new Vector3(
                        Mathf.Max(b.extents.x * 0.9f, 0.2f),
                        triggerCheckSize * 0.5f,
                        Mathf.Max(b.extents.z * 0.9f, 0.2f));
                    eventTriggered = OverlapBoxHitsPlayer(b.center + Vector3.up * (triggerCheckSize * 0.5f), half);
                }
                if (eventTriggered) Go(Phase.Warning);
                break;
            }

            case Phase.Warning:
            {
                if (shakeBeforeFall)
                {
                    Vector3 p = transform.position;
                    p.x = startPos.x + Mathf.Sin(Time.time * 55f) * shakeIntensity;
                    p.z = startPos.z + Mathf.Cos(Time.time * 47f) * shakeIntensity;
                    transform.position = p;
                }
                if (timer >= fallDelay)
                {
                    transform.position = startPos; // убрать смещение от дрожания
                    StartFalling();
                    Go(Phase.Falling);
                }
                break;
            }

            case Phase.Falling:
                // Падает физикой; ждём, пока плита не скроется/не остановится.
                break;

            case Phase.Waiting:
                if (respawn)
                {
                    // Не возвращаем плиту, пока игрок стоит в месте её появления.
                    if (timer >= respawnDelay && !PlayerAboveStart()) Go(Phase.Respawn);
                }
                else if (timer >= destroyDelay)
                {
                    Destroy(gameObject);
                }
                break;

            case Phase.Respawn:
            {
                float k = Mathf.Clamp01(timer / 0.5f);
                transform.position = Vector3.Lerp(startPos - Vector3.up * 8f, startPos, k);
                if (k >= 1f)
                {
                    transform.rotation = startRot;
                    rb.isKinematic = true;
                    rb.useGravity = false;
                    if (meshCollider != null) meshCollider.enabled = true;
                    eventTriggered = false;
                    Go(Phase.Idle);
                }
                break;
            }
        }
    }

    void StartFalling()
    {
        if (meshCollider != null)
        {
            // Unity запрещает динамику с non-convex MeshCollider — делаем convex.
            meshCollider.convex = true;
            meshCollider.enabled = true;
        }
        rb.isKinematic = false;
        rb.useGravity = true;
        rb.velocity = Vector3.down * gravityMultiplier; // лёгкий старт вниз

        StartCoroutine(ScheduleAfterFall());
    }

    System.Collections.IEnumerator ScheduleAfterFall()
    {
        // Немного ждём падения, затем прячем плиту (или ставим на таймер возврата).
        yield return new WaitForSeconds(0.6f);
        if (meshCollider != null) meshCollider.enabled = false;
        if (respawn)
        {
            rb.isKinematic = true;
            rb.useGravity = false;
            transform.position = startPos - Vector3.up * 8f; // спрятана под сценой
            Go(Phase.Waiting);
        }
        else
        {
            // Плита остаётся лежать там, где упала, и уничтожается по destroyDelay.
            Go(Phase.Waiting);
        }
    }

    void RespawnPlatte()
    {
        Go(Phase.Respawn);
    }

    // Игрок в зоне появления плиты?
    bool PlayerAboveStart()
    {
        Bounds b = PlatteBounds();
        Vector3 half = new Vector3(
            Mathf.Max(b.extents.x, 0.5f),
            2f,
            Mathf.Max(b.extents.z, 0.5f));
        return OverlapBoxHitsPlayer(startPos + Vector3.up * 1f, half);
    }

    bool OverlapBoxHitsPlayer(Vector3 center, Vector3 halfExtents)
    {
        Collider[] hits = Physics.OverlapBox(center, halfExtents, transform.rotation);
        for (int i = 0; i < hits.Length; i++)
            if (hits[i].CompareTag(playerTag)) return true;
        return false;
    }

    Bounds PlatteBounds()
    {
        if (meshCollider != null) return meshCollider.bounds;
        Collider c = GetComponent<Collider>();
        return c != null ? c.bounds : new Bounds(transform.position, Vector3.one);
    }

    void Go(Phase next)
    {
        phase = next;
        timer = 0f;
    }
}
