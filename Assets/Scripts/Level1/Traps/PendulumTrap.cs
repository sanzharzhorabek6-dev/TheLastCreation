using UnityEngine;
using UnityEngine.Events;

// Ловушка-маятник: просто повесьте этот скрипт на любой объект (лезвие, бревно, шар) —
// и он сам начнёт качаться вокруг точки подвеса над собой. Ничего назначать не нужно:
// точка подвеса берётся по верхней грани коллайдера, урон считается по реальному
// пересечению коллайдера объекта с коллайдером игрока.
public sealed class PendulumTrap : MonoBehaviour
{
    [Header("Качание")]
    [Tooltip("Максимальный угол отклонения от вертикали, в градусах.")]
    public float amplitude = 45f;
    [Tooltip("Скорость качания (частота). Больше — быстрее.")]
    public float speed = 1.4f;
    [Tooltip("Сдвиг фазы в радианах (0..6.28). Ставьте разный соседним маятникам, чтобы они качались вразнобой.")]
    public float phaseOffset = 0f;
    [Tooltip("Ось, вокруг которой качается маятник (локальная для объекта). По умолчанию — вперёд, качание из стороны в сторону.")]
    public Vector3 swingAxisLocal = Vector3.forward;
    [Tooltip("Дополнительный подъём точки подвеса над верхней гранью коллайдера (для «верёвки»).")]
    public float pivotLift = 0.1f;

    [Header("Урон")]
    [Tooltip("Урон игроку при касании лезвия.")]
    public float damage = 45f;
    [Tooltip("Минимальная пауза между ударами по игроку, сек.")]
    public float hitCooldown = 0.8f;
    [Tooltip("Вызывается каждый раз, когда лезвие задевает игрока.")]
    public UnityEvent onPlayerHit;

    Vector3 startPosition;
    Quaternion startRotation;
    Vector3 pivotPoint;
    Vector3 swingAxis;
    float lastHitTime = -10f;

    void Awake()
    {
        startPosition = transform.position;
        startRotation = transform.rotation;
        swingAxis = transform.TransformDirection(swingAxisLocal).normalized;

        // Точка подвеса — верхняя грань коллайдера объекта (+ pivotLift).
        Collider col = GetComponent<Collider>();
        if (col == null)
        {
            BoxCollider box = gameObject.AddComponent<BoxCollider>();
            box.size = new Vector3(1f, 2.5f, 0.3f); // «лезвие» по умолчанию
            col = box;
        }
        pivotPoint = col.bounds.center + Vector3.up * (col.bounds.extents.y + pivotLift);
    }

    void Update()
    {
        // Каждый кадр начинаем от исходного положения и поворачиваем вокруг подвеса —
        // так маятник нельзя «увести» столкновениями с другими объектами.
        transform.SetPositionAndRotation(startPosition, startRotation);
        float angle = Mathf.Sin((Time.time * speed) + phaseOffset) * amplitude;
        transform.RotateAround(pivotPoint, swingAxis, angle);

        CheckHit();
    }

    // Урон по реальному пересечению коллайдера маятника с коллайдером игрока.
    void CheckHit()
    {
        if (Time.time - lastHitTime < hitCooldown) return;
        PlayerHealth player = PlayerHealth.Current;
        if (player == null) return;

        Collider playerCollider = player.GetComponent<Collider>();
        Collider myCollider = GetComponent<Collider>();
        if (playerCollider == null || myCollider == null) return;

        Vector3 direction;
        float distance;
        bool overlap = Physics.ComputePenetration(
            myCollider, myCollider.transform.position, myCollider.transform.rotation,
            playerCollider, playerCollider.transform.position, playerCollider.transform.rotation,
            out direction, out distance);
        if (!overlap) return;

        lastHitTime = Time.time;
        player.TakeDamage(damage, "Маятник");
        onPlayerHit.Invoke();
    }

    // Подвес и крайние точки траектории лезвия в окне Scene.
    void OnDrawGizmosSelected()
    {
        Collider col = GetComponent<Collider>();
        if (col == null)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireCube(transform.position, new Vector3(1f, 2.5f, 0.3f));
            return;
        }

        Vector3 pivot = col.bounds.center + Vector3.up * (col.bounds.extents.y + pivotLift);
        Vector3 axis = transform.TransformDirection(swingAxisLocal).normalized;
        Vector3 toCenter = col.bounds.center - pivot;

        // Подвес и «верёвка».
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(pivot, 0.15f);
        Gizmos.DrawLine(pivot, transform.position);

        // Два крайних положения лезвия.
        Gizmos.color = new Color(1f, 0.25f, 0.2f, 0.75f);
        DrawExtreme(pivot, axis, toCenter, amplitude);
        DrawExtreme(pivot, axis, toCenter, -amplitude);
    }

    // Рисует лезвие, повёрнутое на угол вокруг подвеса.
    void DrawExtreme(Vector3 pivot, Vector3 axis, Vector3 toCenter, float angle)
    {
        Quaternion rot = Quaternion.AngleAxis(angle, axis);
        Vector3 center = pivot + rot * toCenter;
        Gizmos.DrawWireCube(center, colSize());
    }

    Vector3 colSize()
    {
        Collider col = GetComponent<Collider>();
        if (col is BoxCollider box) return box.size;
        return col != null ? col.bounds.size : Vector3.one;
    }
}
