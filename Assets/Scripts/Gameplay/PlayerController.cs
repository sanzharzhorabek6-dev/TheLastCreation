using UnityEngine;
using UnityEngine.UI;

// Управление: WASD — ходьба, Shift — бег, Ctrl (зажат) или C (переключение) — приседание,
// Space из приседа — попытка встать (и прыжок, если над головой свободно),
// E — схватиться за стену/уступ, WASD — перемещение по стене, Space — оттолкнуться от стены.
[RequireComponent(typeof(CharacterController))]
public sealed class PlayerController : MonoBehaviour
{
    // Блокирует управление, например во время диалога.
    public static bool InputLocked;

    public float walkSpeed = 3.2f;
    public float runSpeed = 6.4f;
    public float crouchSpeed = 1.7f;
    public float standHeight = 1.8f;
    public float crouchHeight = 1.0f;

    [Header("Crouch")]
    // Ctrl — присед на удержание, C — присед переключением.
    public KeyCode crouchHoldKey = KeyCode.LeftControl;
    public KeyCode crouchToggleKey = KeyCode.C;
    public float gravity = 22f;
    public float jumpSpeed = 7.6f;
    public float turnSpeed = 12f;
    // Ссылка на визуальный объект (необязательно). Скрипт его больше не двигает и не масштабирует.
    public Transform visual;

    [Header("Climbing")]
    public KeyCode grabKey = KeyCode.E;
    public float wallCheckDistance = 0.7f;
    public float climbUpSpeed = 2.2f;
    public float climbSideSpeed = 1.8f;
    public float climbCooldown = 0.4f;
    // Слой карабкаемых стен. Если пусто — в Awake берём слой "Climbable".
    public LayerMask climbableLayer;

    [Header("Climb Hint")]
    // Подсказка рядом с лианами/стеной. Клавиша берётся из grabKey (по умолчанию E).
    public string climbHintMessage = "Нажмите [E], чтобы лезть по лианам";
    public float hintCheckDistance = 2.2f;
    // Опционально: готовый UI Text на сцене. Если не назначен — создаём сами через Overlay Canvas.
    public Text customHintText;

    [Header("Animation")]
    [SerializeField] private Animator animator;

    [Header("Audio")]
    public AudioClip jumpClip;
    public AudioClip runClip;

    public bool IsCrouching => crouching;
    public bool IsRunning { get; private set; }
    public bool IsClimbing => climbing;
    public float Speed01 { get; private set; }

    CharacterController controller;
    float verticalVelocity;
    float currentHeight;
    bool crouching;
    bool climbing;
    bool movingOnWall;
    // Автоматически встать, как только над головой освободится место
    // (после неудачной попытки встать или отпускания удержания).
    bool autoStandWhenFree;
    float blockedNoticeCooldown = -10f;
    // Буфер для проверки свободного места над головой (без аллокаций).
    static readonly Collider[] standCheckBuffer = new Collider[16];
    float climbCooldownTimer;
    Vector3 wallNormal;
    float mantleTimer;
    Vector3 mantleDirection;

    // --- Подсказка о лазании ---
    Text hintText;
    CanvasGroup hintGroup;
    float hintAlpha;
    const float HintFadeSpeed = 8f;

    // Параметры AnimatorController (генерируется Assets/Editor/SetupPlayerAnimator.cs).
    static readonly int SpeedParam = Animator.StringToHash("Speed");
    static readonly int IsGroundedParam = Animator.StringToHash("IsGrounded");
    static readonly int IsCrouchingParam = Animator.StringToHash("IsCrouching");
    static readonly int IsClimbingParam = Animator.StringToHash("IsClimbing");
    static readonly int IsMovingOnWallParam = Animator.StringToHash("IsMovingOnWall");
    static readonly int JumpParam = Animator.StringToHash("Jump");

    // Аудио: одиночный прыжок и зацикленный звук бега.
    AudioSource sfxSource;
    AudioSource runSource;

    void Awake()
    {
        // InputLocked — статический и переживает выгрузку сцены: если прошлое
        // прохождение оборвалось при заблокированном вводе (диалог, мини-игра,
        // справочник), новая сцена стартовала «замороженной» (игрок не двигается,
        // камера не вращается, курсор не блокируется). Свежая сцена обязана
        // начинаться с чистым вводом и запущенным временем.
        InputLocked = false;
        if (Time.timeScale == 0f) Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        controller = GetComponent<CharacterController>();
        currentHeight = standHeight;
        ApplyHeight();
        if (animator == null) animator = GetComponentInChildren<Animator>();

        // Прыжок — через PlayOneShot на общем источнике.
        sfxSource = GetComponent<AudioSource>();
        if (sfxSource == null) sfxSource = gameObject.AddComponent<AudioSource>();

        // Отдельный зацикленный источник для шагов бега.
        runSource = gameObject.AddComponent<AudioSource>();
        runSource.loop = true;
        runSource.playOnAwake = false;
        runSource.clip = runClip;

        // Если маска не назначена в инспекторе — используем слой "Climbable".
        if (climbableLayer.value == 0)
        {
            climbableLayer = LayerMask.GetMask("Climbable");
            if (climbableLayer.value == 0)
                Debug.LogWarning("PlayerController: маска не назначена и слой \"Climbable\" не найден — стены не будут обнаруживаться. Назначьте Climbable Layer в инспекторе.");
        }
    }

    void Update()
    {
        bool locked = InputLocked;
        float dt = Time.deltaTime;

        climbCooldownTimer = Mathf.Max(0f, climbCooldownTimer - dt);
        if (mantleTimer > 0f) mantleTimer -= dt;

        float h = locked ? 0f : Input.GetAxisRaw("Horizontal");
        float v = locked ? 0f : Input.GetAxisRaw("Vertical");
        bool holdCrouch = !locked && Input.GetKey(crouchHoldKey);
        bool pressToggleCrouch = !locked && Input.GetKeyDown(crouchToggleKey);
        bool pressJump = !locked && Input.GetKeyDown(KeyCode.Space);
        bool pressGrab = !locked && Input.GetKeyDown(grabKey);

        if (climbing) UpdateClimbing(h, v, pressJump, dt);
        else UpdateLocomotion(h, v, holdCrouch, pressToggleCrouch, pressJump, pressGrab, locked, dt);

        UpdateClimbHint(dt);
        UpdateAnimator();
    }

    void UpdateLocomotion(float h, float v, bool holdCrouch, bool pressToggleCrouch, bool pressJump, bool pressGrab, bool locked, float dt)
    {
        // --- Присед и вставание ---
        // Удержание (Ctrl): держим — сидим; отпустили — встаём автоматически,
        // как только CanStandUp() станет true (под низким потолком остаёмся в приседе).
        if (holdCrouch)
        {
            crouching = true;
            autoStandWhenFree = true;
        }
        else if (crouching && autoStandWhenFree && CanStandUp())
        {
            crouching = false;
        }

        // Переключение (C): сесть / встать. Встать можно только при свободном месте,
        // иначе остаёмся в приседе и встанем автоматически, когда место освободится.
        if (pressToggleCrouch)
        {
            if (crouching)
            {
                if (CanStandUp()) crouching = false;
                else
                {
                    autoStandWhenFree = true;
                    NoticeBlockedStand();
                }
            }
            else
            {
                crouching = true;
                autoStandWhenFree = false;
            }
        }

        // Высота капсулы растёт только если isCrouching сброшен:
        // под низким потолком crouching остаётся true и CharacterController не выпрямляется.
        float targetHeight = crouching ? crouchHeight : standHeight;
        currentHeight = Mathf.MoveTowards(currentHeight, targetHeight, dt * 5f);
        ApplyHeight();

        Vector3 input = new Vector3(h, 0f, v);
        if (input.sqrMagnitude > 1f) input.Normalize();

        Vector3 forward = Vector3.forward;
        Vector3 right = Vector3.right;
        if (Camera.main != null)
        {
            forward = Vector3.ProjectOnPlane(Camera.main.transform.forward, Vector3.up).normalized;
            right = Vector3.ProjectOnPlane(Camera.main.transform.right, Vector3.up).normalized;
        }
        Vector3 move = forward * input.z + right * input.x;

        bool run = !crouching && !locked && Input.GetKey(KeyCode.LeftShift) && input.sqrMagnitude > 0.01f;
        float speed = crouching ? crouchSpeed : (run ? runSpeed : walkSpeed);
        IsRunning = run;

        if (controller.isGrounded && verticalVelocity < 0f) verticalVelocity = -2f;
        if (controller.isGrounded && !locked && pressJump)
        {
            if (crouching)
            {
                // Space из приседа — сначала пытаемся встать. Низкий потолок —
                // остаёмся сидя (высота и анимация не меняются).
                if (CanStandUp())
                {
                    crouching = false;
                    autoStandWhenFree = false;
                    currentHeight = standHeight;
                    ApplyHeight();
                    verticalVelocity = jumpSpeed;
                    if (animator != null) animator.SetTrigger(JumpParam);
                    if (jumpClip != null && sfxSource != null) sfxSource.PlayOneShot(jumpClip);
                }
                else
                {
                    autoStandWhenFree = true;
                    NoticeBlockedStand();
                }
            }
            else
            {
                verticalVelocity = jumpSpeed;
                if (animator != null) animator.SetTrigger(JumpParam);
                if (jumpClip != null && sfxSource != null) sfxSource.PlayOneShot(jumpClip);
            }
        }

        // Схватиться за стену: в воздухе — автоматически при движении в стену,
        // с земли — по клавише grabKey (E), если стена перед игроком.
        if (!crouching && climbCooldownTimer <= 0f)
        {
            RaycastHit wallHit;
            if (RaycastWall(out wallHit))
            {
                bool pushingIntoWall = move.sqrMagnitude > 0.01f && Vector3.Dot(move, wallHit.normal) < -0.4f;
                bool airborne = !controller.isGrounded && verticalVelocity < 0.5f;
                if ((airborne && pushingIntoWall) || pressGrab)
                {
                    GrabWall(wallHit);
                    return;
                }
            }
        }

        verticalVelocity -= gravity * dt;

        Vector3 velocity = move * speed;
        if (mantleTimer > 0f)
        {
            // Небольшой рывок вперёд после перелезания через край стены.
            move = mantleDirection;
            velocity = mantleDirection * walkSpeed * 1.2f;
        }
        velocity.y = verticalVelocity;
        controller.Move(velocity * dt);

        if (move.sqrMagnitude > 0.01f)
        {
            Quaternion target = Quaternion.LookRotation(move);
            transform.rotation = Quaternion.Slerp(transform.rotation, target, turnSpeed * dt);
        }

        Speed01 = Mathf.Clamp01(new Vector3(controller.velocity.x, 0f, controller.velocity.z).magnitude / runSpeed);

        // Зацикленный звук бега: ходьба pitch 0.85, бег 1.15; в воздухе/на месте — пауза.
        bool movingGrounded = controller.isGrounded && move.sqrMagnitude > 0.01f;
        if (runSource != null && runClip != null)
        {
            if (movingGrounded)
            {
                runSource.pitch = run ? 1.15f : 0.85f;
                if (!runSource.isPlaying) runSource.Play();
            }
            else if (runSource.isPlaying)
            {
                runSource.Pause();
            }
        }
    }

    void UpdateClimbing(float h, float v, bool pressJump, float dt)
    {
        IsRunning = false;
        Speed01 = 0f;
        if (runSource != null && runSource.isPlaying) runSource.Pause();

        // Проверяем, что стена ещё перед нами.
        RaycastHit hit;
        bool wallPresent = RaycastWall(out hit);
        if (wallPresent) wallNormal = hit.normal;
        else if (v > 0.1f)
        {
            // Дошли до верха стены — перелезаем на неё.
            mantleTimer = 0.3f;
            mantleDirection = -wallNormal;
            verticalVelocity = jumpSpeed * 0.9f;
            ReleaseWall();
            return;
        }
        else
        {
            // Стена кончилась — просто падаем.
            ReleaseWall();
            return;
        }

        if (pressJump)
        {
            // Отталкиваемся от стены.
            mantleTimer = 0.25f;
            mantleDirection = -wallNormal;
            verticalVelocity = jumpSpeed * 0.8f;
            ReleaseWall();
            return;
        }

        // Движение по стене: A/D — в стороны, W/S — вверх/вниз.
        // «Вправо вдоль стены» для игрока, стоящего лицом к стене:
        // forward игрока = -wallNormal, значит right = Cross(up, -wallNormal).
        Vector3 wallRight = Vector3.Cross(Vector3.up, -wallNormal).normalized;
        movingOnWall = (h * h + v * v) > 0.01f;

        Vector3 velocity = wallRight * (h * climbSideSpeed) + Vector3.up * (v * climbUpSpeed);
        velocity -= wallNormal * 0.5f; // прижимаемся к стене
        controller.Move(velocity * dt);

        // Спустились до земли — отпускаем стену.
        if (controller.isGrounded && v < -0.1f)
        {
            ReleaseWall();
            return;
        }

        // Плавно разворачиваемся лицом к стене.
        Quaternion faceWall = Quaternion.LookRotation(-wallNormal);
        transform.rotation = Quaternion.Slerp(transform.rotation, faceWall, turnSpeed * dt);

        // Возвращаем рост, если хват произошёл из приседа.
        currentHeight = Mathf.MoveTowards(currentHeight, standHeight, dt * 5f);
        ApplyHeight();
    }

    void UpdateAnimator()
    {
        if (animator == null) return;
        animator.SetFloat(SpeedParam, Speed01, 0.1f, Time.deltaTime);
        animator.SetBool(IsGroundedParam, controller.isGrounded);
        animator.SetBool(IsCrouchingParam, crouching);
        animator.SetBool(IsClimbingParam, climbing);
        animator.SetBool(IsMovingOnWallParam, climbing && movingOnWall);
    }

    void GrabWall(RaycastHit hit)
    {
        climbing = true;
        movingOnWall = false;
        wallNormal = hit.normal;
        verticalVelocity = 0f;

        // Ставим игрока снаружи стены (на радиус капсулы + зазор) и разворачиваем лицом к ней.
        // hit.normal направлен ОТ стены, поэтому прибавляем его, чтобы остаться снаружи.
        Vector3 targetPosition = hit.point + wallNormal * (controller.radius + 0.05f);
        targetPosition.y = transform.position.y;
        controller.enabled = false;
        transform.position = targetPosition;
        controller.enabled = true;
        transform.rotation = Quaternion.LookRotation(-wallNormal);
    }

    void ReleaseWall()
    {
        climbing = false;
        movingOnWall = false;
        climbCooldownTimer = climbCooldown;
    }

    // Ищем стену (только слой Climbable) перед грудью игрока.
    bool RaycastWall(out RaycastHit hit)
    {
        Vector3 origin = transform.position + Vector3.up * (currentHeight * 0.6f);
        if (Physics.Raycast(origin, transform.forward, out hit, wallCheckDistance + controller.radius, climbableLayer, QueryTriggerInteraction.Ignore))
        {
            if (hit.collider.transform.IsChildOf(transform)) return false;
            if (Mathf.Abs(hit.normal.y) > 0.3f) return false; // слишком пологая поверхность — не стена
            return true;
        }
        return false;
    }

    // --- Подсказка о лазании ---

    // Показываем подсказку, когда игрок НЕ лезет, но перед ним в пределах
    // hintCheckDistance есть поверхность слоя Climbable (та же проверка, что RaycastWall).
    void UpdateClimbHint(float dt)
    {
        bool shouldShow = !climbing && !crouching && HintRaycastWall();

        if (hintText == null) EnsureHintUi();

        // При начале карабканья (GrabWall) подсказка скрывается сама: climbing == true.
        if (hintText != null && hintText.gameObject.activeSelf != shouldShow && hintGroup == null)
        {
            // Пользовательский Text без CanvasGroup — просто вкл/выкл.
            hintText.gameObject.SetActive(shouldShow);
            return;
        }

        float target = shouldShow ? 1f : 0f;
        hintAlpha = Mathf.MoveTowards(hintAlpha, target, HintFadeSpeed * dt);
        if (hintGroup != null)
        {
            hintGroup.alpha = hintAlpha;
            bool visible = hintAlpha > 0.01f;
            if (hintGroup.gameObject.activeSelf != visible) hintGroup.gameObject.SetActive(visible);
        }
        else if (hintText != null && hintText.canvas != null)
        {
            Color c = hintText.color;
            c.a = hintAlpha;
            hintText.color = c;
        }
    }

    // Тот же луч, что RaycastWall, но на дистанцию hintCheckDistance (для подсказки).
    bool HintRaycastWall()
    {
        Vector3 origin = transform.position + Vector3.up * (currentHeight * 0.6f);
        RaycastHit hit;
        if (Physics.Raycast(origin, transform.forward, out hit, hintCheckDistance, climbableLayer, QueryTriggerInteraction.Ignore))
        {
            if (hit.collider.transform.IsChildOf(transform)) return false;
            if (Mathf.Abs(hit.normal.y) > 0.3f) return false;
            return true;
        }
        return false;
    }

    // Лениво создаём полупрозрачную подсказку внизу по центру экрана,
    // если customHintText не назначен в Inspector.
    void EnsureHintUi()
    {
        if (customHintText != null)
        {
            hintText = customHintText;
            if (customHintText.TryGetComponent(out hintGroup)) hintGroup.alpha = 0f;
            else
            {
                Color c = hintText.color; c.a = 0f; hintText.color = c;
                hintAlpha = 0f;
            }
            hintText.gameObject.SetActive(false);
            return;
        }

        GameObject canvasObj = new GameObject("ClimbHintCanvas");
        canvasObj.transform.SetParent(null);
        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvasObj.AddComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        canvasObj.GetComponent<CanvasScaler>().referenceResolution = new Vector2(1920f, 1080f);
        canvasObj.AddComponent<GraphicRaycaster>();

        // Полупрозрачная подложка под текстом.
        GameObject bgObj = new GameObject("HintBackground");
        bgObj.transform.SetParent(canvasObj.transform, false);
        Image bg = bgObj.AddComponent<Image>();
        bg.color = new Color(0f, 0f, 0f, 0.45f);
        bg.raycastTarget = false;
        RectTransform bgRect = bgObj.GetComponent<RectTransform>();
        bgRect.anchorMin = new Vector2(0.5f, 0f);
        bgRect.anchorMax = new Vector2(0.5f, 0f);
        bgRect.pivot = new Vector2(0.5f, 0f);
        bgRect.anchoredPosition = new Vector2(0f, 40f);
        bgRect.sizeDelta = new Vector2(620f, 64f);

        GameObject textObj = new GameObject("HintText");
        textObj.transform.SetParent(bgObj.transform, false);
        hintText = textObj.AddComponent<Text>();
        hintText.text = climbHintMessage;
        hintText.fontSize = 30;
        hintText.color = Color.white;
        hintText.alignment = TextAnchor.MiddleCenter;
        hintText.raycastTarget = false;
        hintText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (hintText.font == null) hintText.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        RectTransform textRect = textObj.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(12f, 4f);
        textRect.offsetMax = new Vector2(-12f, -4f);

        // CanvasGroup на подложке — через неё делаем плавное появление.
        hintGroup = bgObj.AddComponent<CanvasGroup>();
        hintGroup.blocksRaycasts = false;
        hintGroup.interactable = false;
        hintGroup.alpha = 0f;
        hintAlpha = 0f;
        bgObj.SetActive(false);
    }

    public void ResetMotion()
    {
        verticalVelocity = 0f;
        crouching = false;
        autoStandWhenFree = false;
        climbing = false;
        movingOnWall = false;
        climbCooldownTimer = 0f;
        currentHeight = standHeight;
        ApplyHeight();
    }

    // Надёжная проверка свободного места над головой: капсула проверяет весь объём,
    // который займёт игрок при выпрямлении (от макушки приседа до полного роста).
    // Игнорирует триггеры (QueryTriggerInteraction.Ignore) и коллайдеры самого игрока.
    bool CanStandUp()
    {
        float radius = controller.radius * 0.9f;
        float feetY = transform.position.y;

        // Нижняя граница — чуть выше текущей макушки: объём, уже занятый
        // присевшим игроком, проверять не нужно (иначе попадём в пол).
        float fromY = feetY + Mathf.Max(currentHeight - 0.05f, radius);
        // Верхняя граница — центр сферы под самой макушкой полного роста.
        float toY = feetY + standHeight - radius;
        if (toY <= fromY) return true; // уже почти во весь рост — вставать некуда и незачем.

        int count = Physics.OverlapCapsuleNonAlloc(
            new Vector3(transform.position.x, fromY, transform.position.z),
            new Vector3(transform.position.x, toY, transform.position.z),
            radius, standCheckBuffer, ~0, QueryTriggerInteraction.Ignore);

        for (int i = 0; i < count; i++)
        {
            Collider c = standCheckBuffer[i];
            if (c == null) continue;
            if (c.transform.IsChildOf(transform)) continue; // коллайдеры самого игрока
            return false; // над головой препятствие
        }
        return true;
    }

    // Сообщение игроку, когда попытка встать заблокирована потолком (не чаще раза в 1.5 с).
    void NoticeBlockedStand()
    {
        if (Time.time - blockedNoticeCooldown < 1.5f) return;
        blockedNoticeCooldown = Time.time;
        Debug.Log("[PlayerController] Над головой нет места — вставание отменено.");
        PlayerHealth.Current?.Notice("Здесь не встать — слишком низкий потолок");
    }

    // Приседание меняет только капсулу CharacterController (height/center).
    // Визуальную модель не трогаем: позу приседа играют анимации Crouch Idle / Crouch Walk.
    void ApplyHeight()
    {
        controller.height = currentHeight;
        controller.center = new Vector3(0f, currentHeight * 0.5f, 0f);
    }
}
