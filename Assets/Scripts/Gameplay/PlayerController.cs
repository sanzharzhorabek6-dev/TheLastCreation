using UnityEngine;

// Управление: WASD — ходьба, Shift — бег, Ctrl (зажат) — приседание.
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
    public Transform visual;

    public bool IsCrouching => crouching;
    public bool IsRunning { get; private set; }
    public float Speed01 { get; private set; }

    CharacterController controller;
    float verticalVelocity;
    float currentHeight;
    bool crouching;

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        currentHeight = standHeight;
        ApplyHeight();
    }

    void Update()
    {
        bool locked = InputLocked;
        float h = locked ? 0f : Input.GetAxisRaw("Horizontal");
        float v = locked ? 0f : Input.GetAxisRaw("Vertical");
        bool holdCrouch = !locked && Input.GetKey(KeyCode.LeftControl);

        if (holdCrouch) crouching = true;
        else if (crouching && CanStand()) crouching = false;

        float targetHeight = crouching ? crouchHeight : standHeight;
        currentHeight = Mathf.MoveTowards(currentHeight, targetHeight, Time.deltaTime * 5f);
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
        if (controller.isGrounded && !locked && !crouching && Input.GetKeyDown(KeyCode.Space))
        {
            verticalVelocity = jumpSpeed;
        }
        verticalVelocity -= gravity * Time.deltaTime;

        Vector3 velocity = move * speed;
        velocity.y = verticalVelocity;
        controller.Move(velocity * Time.deltaTime);

        if (move.sqrMagnitude > 0.01f)
        {
            Quaternion target = Quaternion.LookRotation(move);
            transform.rotation = Quaternion.Slerp(transform.rotation, target, turnSpeed * Time.deltaTime);
        }

        Speed01 = Mathf.Clamp01(new Vector3(controller.velocity.x, 0f, controller.velocity.z).magnitude / runSpeed);
    }

    public void ResetMotion()
    {
        verticalVelocity = 0f;
        crouching = false;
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

    void ApplyHeight()
    {
        controller.height = currentHeight;
        controller.center = new Vector3(0f, currentHeight * 0.5f, 0f);
        if (visual != null)
        {
            visual.localPosition = new Vector3(0f, currentHeight * 0.5f, 0f);
            visual.localScale = new Vector3(0.75f, currentHeight * 0.5f, 0.75f);
        }
    }
}
