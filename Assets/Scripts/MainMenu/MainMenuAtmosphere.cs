using UnityEngine;

// Кинематографичная камера, левитация и вращение артефакта, пульсация глаз Хранителя.
public sealed class MainMenuAtmosphere : MonoBehaviour
{
    [Header("Camera")]
    public Camera targetCamera;
    public Vector3 orbitCenter = new Vector3(0f, 2.6f, 0f);
    public Vector3 lookTarget = new Vector3(-1.8f, 2.6f, 0f);
    public float orbitRadius = 9.5f;
    public float swayAngle = 0.22f;
    public float swaySpeed = 0.08f;
    public float parallax = 1.2f;

    

    
    MaterialPropertyBlock block;
    Vector3 artifactBasePos;
    float artifactLightBase;
    Vector2 smoothedMouse;

    void Awake()
    {
        block = new MaterialPropertyBlock();
    }

    void Start()
    {
        
    }

    void Update()
    {
        float t = Time.time;
        UpdateCamera(t);
        
    }

    void UpdateCamera(float t)
    {
        if (targetCamera == null) return;

        float angle = Mathf.Sin(t * swaySpeed * Mathf.PI * 2f) * swayAngle;
        float height = Mathf.Sin(t * 0.11f) * 0.35f;
        Vector3 pos = orbitCenter + new Vector3(Mathf.Sin(angle) * orbitRadius, height, -Mathf.Cos(angle) * orbitRadius);

        Vector2 mouse = Vector2.zero;
        if (Screen.width > 0 && Screen.height > 0)
        {
            Vector3 m = Input.mousePosition;
            mouse = new Vector2(m.x / Screen.width - 0.5f, m.y / Screen.height - 0.5f);
        }
        smoothedMouse = Vector2.Lerp(smoothedMouse, mouse, Time.unscaledDeltaTime * 3f);
        float sensitivity = MainMenuSettings.MouseSensitivity;
        pos += new Vector3(smoothedMouse.x * parallax * sensitivity, smoothedMouse.y * parallax * sensitivity * 0.5f, 0f);

        targetCamera.transform.position = pos;
        targetCamera.transform.LookAt(lookTarget);
    }

    
}
