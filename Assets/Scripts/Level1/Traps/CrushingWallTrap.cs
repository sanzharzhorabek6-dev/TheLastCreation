using UnityEngine;
using UnityEngine.Events;

// Стены-прессы: две плиты напротив друг друга медленно открываются,
// а затем резко захлопываются. Игрок должен успеть пробежать в открытой фазе.
// Движение — по локальной оси X родителя, поэтому префаб ловушки
// можно вращать в сцене под любым углом.
public sealed class CrushingWallTrap : MonoBehaviour
{
    [Header("Стены")]
    [Tooltip("Левая плита (двигается по локальной оси X родителя).")]
    public Transform leftWall;
    [Tooltip("Правая плита (двигается по локальной оси X родителя).")]
    public Transform rightWall;
    [Tooltip("Половина ширины прохода в открытом состоянии (расстояние от центра до каждой стены).")]
    public float openX = 2.2f;
    [Tooltip("Половина ширины прохода в закрытом состоянии. Плиты сами не зайдут друг на друга: реальный минимум = половина толщины плиты + 0.02.")]
    public float closedX = 0.35f;
    [Tooltip("Толщина плиты по локальной оси X. Нужна, чтобы при закрытии плиты упёрлись друг в друга, а не пересекались.")]
    public float wallThickness = 0.6f;
    [Tooltip("Глубина плиты по локальной оси Z (для зоны проверки игрока и Gizmos).")]
    public float wallDepth = 3f;
    [Tooltip("Высота плиты (для зоны проверки игрока и Gizmos).")]
    public float wallHeight = 3f;

    [Header("Тайминг цикла")]
    [Tooltip("Задержка перед первым запуском цикла. Ставьте разную для нескольких ловушек в ряду — получатся «волны».")]
    public float startDelay = 0f;
    [Tooltip("Время плавного открытия стен, сек.")]
    public float openDuration = 2.5f;
    [Tooltip("Пауза в открытом состоянии перед захлопыванием, сек.")]
    public float openDelay = 1f;
    [Tooltip("Время резкого закрытия стен, сек.")]
    public float closeDuration = 0.25f;
    [Tooltip("Пауза в закрытом состоянии перед новым циклом, сек.")]
    public float closedDelay = 0.8f;

    [Header("Урон и событие")]
    [Tooltip("Урон игроку, если его зажало между плитами (100 = мгновенная смерть и возврат к чекпоинту).")]
    public float crushDamage = 100f;
    [Tooltip("Вызывается один раз за сжатие, когда игрок задет или зажат плитами в фазе закрытия.")]
    public UnityEvent onPlayerCrushed;

    enum Phase { StartDelay, Opening, OpenPause, Closing, ClosedPause }

    Phase phase = Phase.StartDelay;
    float timer;
    bool crushedThisCycle;
    // Текущее расстояние от центра до каждой стены.
    float currentX;

    // Реальная позиция закрытия: плиты смыкаются внутренними гранями, но не пересекаются.
    float EffectiveClosedX => Mathf.Max(closedX, wallThickness * 0.5f + 0.02f);

    void Start()
    {
        timer = startDelay;
        currentX = openX;
        SetWalls(openX);
        SetupWallBody(leftWall);
        SetupWallBody(rightWall);
    }

    // Плите нужен kinematic Rigidbody, чтобы её коллайдер физически
    // сталкивался с коллайдером игрока (CharacterController) при движении.
    void SetupWallBody(Transform wall)
    {
        if (wall == null) return;
        if (wall.GetComponent<Collider>() == null)
        {
            BoxCollider box = wall.gameObject.AddComponent<BoxCollider>();
            box.size = new Vector3(wallThickness, wallHeight, wallDepth);
            box.center = new Vector3(0f, wallHeight * 0.5f, 0f);
        }
        Rigidbody body = wall.GetComponent<Rigidbody>();
        if (body == null) body = wall.gameObject.AddComponent<Rigidbody>();
        body.isKinematic = true;
        body.useGravity = false;
        body.interpolation = RigidbodyInterpolation.Interpolate;
    }

    void Update()
    {
        float dt = Time.deltaTime;
        timer -= dt;

        switch (phase)
        {
            case Phase.StartDelay:
                if (timer <= 0f) Go(Phase.Opening, openDuration);
                break;

            case Phase.Opening:
                // Медленное плавное открытие: t от 0 до 1, стены идут от закрытого положения к openX.
                currentX = Mathf.Lerp(EffectiveClosedX, openX, 1f - timer / openDuration);
                SetWalls(currentX);
                if (timer <= 0f) Go(Phase.OpenPause, openDelay);
                break;

            case Phase.OpenPause:
                if (timer <= 0f) Go(Phase.Closing, closeDuration);
                break;

            case Phase.Closing:
                // Резкое захлопывание: движение линейное и очень быстрое.
                currentX = Mathf.Lerp(openX, EffectiveClosedX, 1f - timer / closeDuration);
                SetWalls(currentX);
                CheckCrush();
                if (timer <= 0f) Go(Phase.ClosedPause, closedDelay);
                break;

            case Phase.ClosedPause:
                // Плиты сомкнуты — добиваем тех, кто оказался между ними.
                SetWalls(EffectiveClosedX);
                CheckCrush();
                if (timer <= 0f) Go(Phase.Opening, openDuration);
                break;
        }
    }

    void Go(Phase next, float duration)
    {
        phase = next;
        timer = duration > 0f ? duration : 0.0001f;
        if (next == Phase.Opening) crushedThisCycle = false;
        if (next == Phase.Closing) crushedThisCycle = false;
    }

    // Ставим обе плиты на текущее расстояние currentX от центра (локальная ось X).
    void SetWalls(float x)
    {
        if (leftWall != null) leftWall.localPosition = new Vector3(-x, 0f, 0f);
        if (rightWall != null) rightWall.localPosition = new Vector3(x, 0f, 0f);
    }

    // Игрок умирает, когда BoxCollider плиты реально накрыл его коллайдер
    // (плиты захлопнулись прямо на игроке).
    void CheckCrush()
    {
        if (crushedThisCycle) return;
        PlayerHealth player = PlayerHealth.Current;
        if (player == null) return;

        Collider playerCollider = player.GetComponent<Collider>();
        if (playerCollider == null) return;

        if (WallOverlapsPlayer(leftWall, playerCollider) || WallOverlapsPlayer(rightWall, playerCollider))
        {
            crushedThisCycle = true;
            player.TakeDamage(crushDamage, "Вас раздавило прессом");
            onPlayerCrushed.Invoke();
        }
    }

    // Пересекается ли коллайдер плиты с коллайдером игрока (по физике, без зон-допусков).
    bool WallOverlapsPlayer(Transform wall, Collider playerCollider)
    {
        if (wall == null) return false;
        Collider wallCollider = wall.GetComponent<Collider>();
        if (wallCollider == null) return false;

        Vector3 direction;
        float distance;
        return Physics.ComputePenetration(
            wallCollider, wallCollider.transform.position, wallCollider.transform.rotation,
            playerCollider, playerCollider.transform.position, playerCollider.transform.rotation,
            out direction, out distance);
    }

    // Границы открытия и закрытия стен в окне Scene.
    void OnDrawGizmos()
    {
        Gizmos.color = new Color(0.3f, 1f, 0.4f, 0.55f); // зелёный — открыто.
        DrawWall(openX);
        Gizmos.color = new Color(1f, 0.25f, 0.2f, 0.75f); // красный — закрыто (реальная позиция смыкания).
        DrawWall(Mathf.Max(closedX, wallThickness * 0.5f + 0.02f));

        // Зона коридора, в которой игрок может быть сдавлен.
        Gizmos.color = new Color(1f, 0.85f, 0.2f, 0.25f);
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.DrawCube(new Vector3(0f, wallHeight * 0.5f, 0f), new Vector3(openX * 2f, wallHeight, wallDepth));
        Gizmos.matrix = Matrix4x4.identity;
    }

    // Рамка плиты на расстоянии x от центра по локальной оси X.
    void DrawWall(float x)
    {
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.DrawWireCube(new Vector3(-x, wallHeight * 0.5f, 0f), new Vector3(wallThickness, wallHeight, wallDepth));
        Gizmos.DrawWireCube(new Vector3(x, wallHeight * 0.5f, 0f), new Vector3(wallThickness, wallHeight, wallDepth));
        Gizmos.matrix = Matrix4x4.identity;
    }
}
