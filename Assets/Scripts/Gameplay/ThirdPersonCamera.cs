using UnityEngine;

// Камера за правым плечом: плавное следование, вращение мышью, не проходит сквозь стены,
// при беге чуть динамичнее (FOV и быстрее догоняет игрока).
// shoulderOffset: X — сдвиг точки обзора вправо, Y — высота на уровне плеч (в приседе — crouchHeightOffset).
public sealed class ThirdPersonCamera : MonoBehaviour
{
    public Transform target;
    public float baseSensitivity = 1.6f;
    public float minPitch = -35f;
    public float maxPitch = 55f;
    public float distance = 3.6f;

    [Header("Shoulder view")]
    // X = 0.55 — камера чуть правее игрока (вид из-за правого плеча),
    // Y = 1.6 — высота точки обзора на уровне плеч стоя.
    public Vector3 shoulderOffset = new Vector3(0.55f, 1.6f, 0f);
    // Высота точки обзора в приседе. Дистанция при приседе НЕ меняется,
    // чтобы камера не утыкалась в спину персонажа.
    public float crouchHeightOffset = 1.05f;

    public float collisionRadius = 0.25f;
    public float walkFov = 62f;
    public float runFov = 68f;

    float yaw;
    float pitch = 10f;
    float currentDistance;
    Vector3 pivot;
    Vector3 pivotVelocity;
    Camera cam;
    PlayerController player;

    void Start()
    {
        cam = GetComponent<Camera>();
        currentDistance = distance;
        if (target == null)
        {
            GameObject found = GameObject.FindWithTag("Player");
            if (found != null) target = found.transform;
        }
        if (target != null)
        {
            player = target.GetComponent<PlayerController>();
            yaw = target.eulerAngles.y;
            pivot = target.position + Vector3.up * shoulderOffset.y;
        }
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void LateUpdate()
    {
        if (target == null) return;

        bool locked = PlayerController.InputLocked;
        if (locked)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
        else
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            float sens = baseSensitivity * MainMenuSettings.MouseSensitivity;
            yaw += Input.GetAxis("Mouse X") * sens;
            pitch = Mathf.Clamp(pitch - Input.GetAxis("Mouse Y") * sens, minPitch, maxPitch);
        }

        bool running = player != null && player.IsRunning;
        bool crouching = player != null && player.IsCrouching;

        // Плавная смена высоты точки обзора: стоя — shoulderOffset.y, в приседе — crouchHeightOffset.
        // Дистанция (distance) при приседе не трогается.
        float smoothTime = running ? 0.14f : 0.08f;
        float pivotHeight = crouching ? crouchHeightOffset : shoulderOffset.y;
        Vector3 desiredPivot = target.position + Vector3.up * pivotHeight;
        pivot = Vector3.SmoothDamp(pivot, desiredPivot, ref pivotVelocity, smoothTime);

        Quaternion rot = Quaternion.Euler(pitch, yaw, 0f);
        Vector3 desired = pivot + rot * Vector3.back * distance + rot * Vector3.right * shoulderOffset.x;

        // Проверка столкновений: луч (SphereCast) идёт от точки обзора к желаемой позиции камеры —
        // смещение вправо уже учтено в dir. Игнорируем триггеры и коллайдеры самого игрока.
        Vector3 dir = desired - pivot;
        float len = dir.magnitude;
        bool blocked = false;
        RaycastHit[] hits = Physics.SphereCastAll(pivot, collisionRadius, dir.normalized, len, ~0, QueryTriggerInteraction.Ignore);
        float nearest = float.MaxValue;
        foreach (RaycastHit hit in hits)
        {
            if (IsPlayerCollider(hit.collider)) continue;
            if (hit.distance < nearest)
            {
                nearest = hit.distance;
                blocked = true;
            }
        }
        float targetDistance = blocked ? Mathf.Max(0.3f, nearest - 0.1f) : distance;
        // Быстро прижимаем камеру к стене и медленно отпускаем: без резких скачков освещения.
        float rate = targetDistance < currentDistance ? 14f : 3f;
        currentDistance = Mathf.Lerp(currentDistance, targetDistance, 1f - Mathf.Exp(-Time.deltaTime * rate));
        transform.position = pivot + rot * Vector3.back * currentDistance + rot * Vector3.right * shoulderOffset.x;
        transform.rotation = Quaternion.LookRotation(pivot - transform.position);

        if (cam != null)
        {
            float fovTarget = running ? runFov : walkFov;
            cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, fovTarget, 1f - Mathf.Exp(-Time.deltaTime * 4f));
        }
    }

    // Коллайдеры самого игрока: его капсула (CharacterController), визуальная модель,
    // любые дочерние объекты и коллайдеры на том же Rigidbody. Камера не должна
    // принимать игрока за стену — иначе при приседе она прыгает ему в спину.
    bool IsPlayerCollider(Collider hitCollider)
    {
        if (hitCollider.transform.IsChildOf(target)) return true;
        // Не ребёнок target, но сидит на общем Rigidbody с игроком.
        if (hitCollider.attachedRigidbody != null &&
            hitCollider.attachedRigidbody.transform.IsChildOf(target)) return true;
        // Страховка: коллайдер с PlayerController/PlayerHealth в родителях.
        if (hitCollider.GetComponentInParent<PlayerController>() != null) return true;
        return false;
    }
}
