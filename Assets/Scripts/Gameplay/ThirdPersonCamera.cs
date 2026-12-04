using UnityEngine;

// Камера за правым плечом: плавное следование, вращение мышью, не проходит сквозь стены,
// при беге чуть динамичнее (FOV и быстрее догоняет игрока).
// Дополнительно: Sprint FOV, покачивание при ходьбе/беге (Head Bob) и наклон при стрейфе (Tilt).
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

    [Header("Sprint FOV")]
    // Базовый FOV в покое и при обычной ходьбе.
    public float baseFov = 62f;
    // На сколько градусов расширяется FOV при беге (62 + 11 = 73).
    public float sprintFovAdd = 11f;
    // Скорость плавного расширения/возврата FOV.
    public float fovLerpSpeed = 5f;

    [Header("Head Bob")]
    public bool enableHeadBob = true;
    // Частота покачивания при обычной ходьбе (Гц).
    public float bobFrequency = 1.8f;
    // Амплитуда покачивания при ходьбе (в метрах).
    public float bobAmplitude = 0.045f;
    // Во сколько раз быстрее и сильнее качает при беге.
    public float sprintBobFrequencyMult = 1.7f;
    public float sprintBobAmplitudeMult = 2.2f;
    // Скорость затухания покачивания в ноль (покой, присед, прыжок, стена).
    public float bobFadeSpeed = 6f;

    [Header("Camera Tilt")]
    // Наклон камеры по Z при стрейфе A/D (в градусах).
    public float tiltAngle = 2f;
    // Скорость плавного наклона и возврата в 0.
    public float tiltLerpSpeed = 7f;

    float yaw;
    float pitch = 10f;
    float currentDistance;
    Vector3 pivot;
    Vector3 pivotVelocity;
    Camera cam;
    PlayerController player;
    // Капсула игрока — для проверки «на земле ли он» (покачивание в воздухе отключено).
    CharacterController playerBody;
    // Текущие сглаженные значения динамики камеры.
    float currentFov;
    float bobPhase;
    float bobIntensity;
    float currentRoll;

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
            playerBody = target.GetComponent<CharacterController>();
            yaw = target.eulerAngles.y;
            pivot = target.position + Vector3.up * shoulderOffset.y;
        }
        currentFov = baseFov;
        if (cam != null) cam.fieldOfView = currentFov;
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

        // «Бежит» = удержан спринт И игрок реально движется (Speed01 > 0.1).
        bool running = player != null && player.IsRunning && player.Speed01 > 0.1f;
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

        UpdateFeel(running, crouching, Time.deltaTime);
    }

    // Динамика камеры «ощущение скорости»: Sprint FOV, наклон при стрейфе и Head Bob.
    // Позиция и поворот уже выставлены в LateUpdate — здесь только добавляем поверх.
    // Присед не ломается: высота точки обзора управляется pivot выше,
    // а покачивание в приседе плавно затухает в ноль.
    void UpdateFeel(bool running, bool crouching, float dt)
    {
        bool grounded = playerBody != null && playerBody.isGrounded;
        bool climbing = player != null && player.IsClimbing;
        float move01 = player != null ? player.Speed01 : 0f;

        // --- Sprint FOV ---
        if (cam != null)
        {
            float fovTarget = baseFov + (running ? sprintFovAdd : 0f);
            currentFov = Mathf.Lerp(currentFov, fovTarget, 1f - Mathf.Exp(-fovLerpSpeed * dt));
            cam.fieldOfView = currentFov;
        }

        // --- Camera Tilt ---
        // При стрейфе A/D камера мягко наклоняется по Z и возвращается в 0 при остановке.
        float strafe = PlayerController.InputLocked ? 0f : Input.GetAxisRaw("Horizontal");
        float rollTarget = move01 > 0.05f ? -strafe * tiltAngle : 0f;
        currentRoll = Mathf.Lerp(currentRoll, rollTarget, 1f - Mathf.Exp(-tiltLerpSpeed * dt));
        if (Mathf.Abs(currentRoll) > 0.001f)
            transform.rotation *= Quaternion.Euler(0f, 0f, currentRoll);

        // --- Head Bob ---
        // Синусоидальное смещение по вертикали (и слегка по горизонтали).
        // Активно только при движении по земле: в покое, приседе, прыжке/воздухе
        // и на стене амплитуда плавно затухает в ноль (bobIntensity -> 0).
        bool bobActive = enableHeadBob && grounded && !crouching && !climbing && move01 > 0.05f;
        bobIntensity = Mathf.MoveTowards(bobIntensity, bobActive ? 1f : 0f, dt * bobFadeSpeed);
        if (bobIntensity > 0.001f)
        {
            float freq = bobFrequency * (running ? sprintBobFrequencyMult : 1f);
            // При медленном шаге качает слабее, на полной скорости — на полную амплитуду.
            float amp = bobAmplitude * (running ? sprintBobAmplitudeMult : 1f)
                         * bobIntensity * Mathf.Clamp01(move01 * 2f);
            bobPhase += dt * Mathf.PI * 2f * freq;
            float vertical = Mathf.Sin(bobPhase) * amp;
            float horizontal = Mathf.Cos(bobPhase * 0.5f) * amp * 0.6f;
            transform.position += transform.right * horizontal + transform.up * vertical;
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
