using UnityEngine;

// Камера за плечом: плавное следование, вращение мышью, не проходит сквозь стены,
// при беге чуть динамичнее (FOV и быстрее догоняет игрока).
public sealed class ThirdPersonCamera : MonoBehaviour
{
    public Transform target;
    public float baseSensitivity = 1.6f;
    public float minPitch = -35f;
    public float maxPitch = 55f;
    public float distance = 3.6f;
    public float shoulderOffset = 0.7f;
    public float heightOffset = 1.5f;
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
            pivot = target.position + Vector3.up * heightOffset;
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

        float smoothTime = running ? 0.14f : 0.08f;
        Vector3 desiredPivot = target.position + Vector3.up * (crouching ? heightOffset - 0.5f : heightOffset);
        pivot = Vector3.SmoothDamp(pivot, desiredPivot, ref pivotVelocity, smoothTime);

        Quaternion rot = Quaternion.Euler(pitch, yaw, 0f);
        Vector3 desired = pivot + rot * Vector3.back * distance + rot * Vector3.right * shoulderOffset;

        Vector3 dir = desired - pivot;
        float len = dir.magnitude;
        bool blocked = false;
        RaycastHit[] hits = Physics.SphereCastAll(pivot, collisionRadius, dir.normalized, len, ~0, QueryTriggerInteraction.Ignore);
        float nearest = float.MaxValue;
        foreach (RaycastHit hit in hits)
        {
            if (hit.collider.transform.IsChildOf(target)) continue;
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
        transform.position = pivot + rot * Vector3.back * currentDistance + rot * Vector3.right * shoulderOffset;
        transform.rotation = Quaternion.LookRotation(pivot - transform.position);

        if (cam != null)
        {
            float fovTarget = running ? runFov : walkFov;
            cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, fovTarget, 1f - Mathf.Exp(-Time.deltaTime * 4f));
        }
    }
}
