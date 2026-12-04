using UnityEngine;

// Управление: WASD — ходьба, Shift — бег, Ctrl (зажат) — приседание,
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

    [Header("Animation")]
    [SerializeField] private Animator animator;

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
    float climbCooldownTimer;
    Vector3 wallNormal;
    float mantleTimer;
    Vector3 mantleDirection;

    // Параметры AnimatorController (генерируется Assets/Editor/SetupPlayerAnimator.cs).
    static readonly int SpeedParam = Animator.StringToHash("Speed");
    static readonly int IsGroundedParam = Animator.StringToHash("IsGrounded");
    static readonly int IsCrouchingParam = Animator.StringToHash("IsCrouching");
    static readonly int IsClimbingParam = Animator.StringToHash("IsClimbing");
    static readonly int IsMovingOnWallParam = Animator.StringToHash("IsMovingOnWall");
    static readonly int JumpParam = Animator.StringToHash("Jump");

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        currentHeight = standHeight;
        ApplyHeight();
        if (animator == null) animator = GetComponentInChildren<Animator>();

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
        bool holdCrouch = !locked && Input.GetKey(KeyCode.LeftControl);
        bool pressJump = !locked && Input.GetKeyDown(KeyCode.Space);
        bool pressGrab = !locked && Input.GetKeyDown(grabKey);

        if (climbing) UpdateClimbing(h, v, pressJump, dt);
        else UpdateLocomotion(h, v, holdCrouch, pressJump, pressGrab, locked, dt);

        UpdateAnimator();
    }

    void UpdateLocomotion(float h, float v, bool holdCrouch, bool pressJump, bool pressGrab, bool locked, float dt)
    {
        if (holdCrouch) crouching = true;
        else if (crouching && CanStand()) crouching = false;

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
        if (controller.isGrounded && !locked && !crouching && pressJump)
        {
            verticalVelocity = jumpSpeed;
            if (animator != null) animator.SetTrigger(JumpParam);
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
    }

    void UpdateClimbing(float h, float v, bool pressJump, float dt)
    {
        IsRunning = false;
        Speed01 = 0f;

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

    public void ResetMotion()
    {
        verticalVelocity = 0f;
        crouching = false;
        climbing = false;
        movingOnWall = false;
        climbCooldownTimer = 0f;
        currentHeight = standHeight;
        ApplyHeight();
    }

    // Проверяем, не упирается ли голова в потолок при выпрямлении.
    bool CanStand()
    {
        float radius = controller.radius * 0.95f;
        Vector3 headCenter = transform.position + Vector3.up * (standHeight - radius);
        Collider[] hits = Physics.OverlapSphere(headCenter, radius, ~0, QueryTriggerInteraction.Ignore);
        foreach (Collider c in hits)
        {
            if (!c.transform.IsChildOf(transform)) return false;
        }
        return true;
    }

    // Приседание меняет только капсулу CharacterController (height/center).
    // Визуальную модель не трогаем: позу приседа играют анимации Crouch Idle / Crouch Walk.
    void ApplyHeight()
    {
        controller.height = currentHeight;
        controller.center = new Vector3(0f, currentHeight * 0.5f, 0f);
    }
}
