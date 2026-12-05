using UnityEngine;
using UnityEngine.AI;

// ИИ мини-монстра: аггро, погоня, возврат на спавн и атака игрока (PlayerHealth.TakeDamage).
// Движение через NavMeshAgent, если рядом есть запечённый NavMesh (режим Auto),
// иначе плавное движение по земле через CharacterController/трансформ с гравитацией.
public sealed class MiniMonsterAI : MonoBehaviour
{
    public enum MovementMode { Auto, NavMesh, ManualTransform }
    enum AIState { Idle, Chase, Return, Attack }

    [Header("Движение")]
    [SerializeField] private MovementMode movementMode = MovementMode.Auto;
    [SerializeField] private float walkSpeed = 2f;
    [SerializeField] private float runSpeed = 5f;
    [SerializeField] private float turnSpeed = 8f;
    [SerializeField] private float gravity = 20f;
    [SerializeField] private LayerMask groundMask = ~0;

    [Header("Агрессия")]
    [SerializeField] private float aggroRadius = 10f;
    [SerializeField] private float chaseMaxDistance = 18f;

    [Header("Атака")]
    [SerializeField] private float attackRange = 1.8f;
    [SerializeField] private float attackDamage = 15f;
    [SerializeField] private float attackCooldown = 1.5f;
    [SerializeField] private float damageDelay = 0.45f;

    [Header("Параметры аниматора (Speed)")]
    [SerializeField] private float idleAnimSpeed = 0f;
    [SerializeField] private float walkAnimSpeed = 1.5f;
    [SerializeField] private float runAnimSpeed = 3.5f;

    [Header("Audio")]
    public AudioClip idleGurgleClip;
    public AudioClip aggroRoarClip;

    const float ReachSpawnDistance = 0.5f;
    const float GroundProbeUp = 1.5f;
    const float GroundProbeDown = 2.5f;

    Animator animator;
    NavMeshAgent agent;
    CharacterController controller;
    AIState state = AIState.Idle;
    Vector3 spawnPoint;
    bool useNavMesh;
    float currentAnimSpeed = -1f;
    float nextAttackTime = -10f;
    float pendingDamage;
    float verticalVelocity;
    AudioSource audioSource;
    bool audioAggro;

    void Awake()
    {
        animator = GetComponent<Animator>();
        if (animator != null) animator.applyRootMotion = false;
        agent = GetComponent<NavMeshAgent>();
        controller = GetComponent<CharacterController>();
        spawnPoint = transform.position;

        // 3D-источник для зацикленных звуков монстра.
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null) audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.spatialBlend = 1f;
        audioSource.maxDistance = 18f;
        audioSource.loop = true;
        audioSource.playOnAwake = false;
    }

    void Start()
    {
        useNavMesh = movementMode == MovementMode.NavMesh;
        if (movementMode == MovementMode.Auto)
        {
            NavMeshHit hit;
            useNavMesh = NavMesh.SamplePosition(transform.position, out hit, 5f, NavMesh.AllAreas);
        }
        if (useNavMesh)
        {
            if (agent == null) agent = gameObject.AddComponent<NavMeshAgent>();
            agent.updateRotation = true;
            agent.stoppingDistance = 0f;
        }
        else if (agent != null)
        {
            agent.enabled = false;
        }
        SetAnimSpeed(idleAnimSpeed);
        UpdateMonsterAudio(false);
    }

    void Update()
    {
        // Отложенный урон: проходит в момент замаха, если игрок всё ещё в радиусе атаки.
        if (pendingDamage > 0f)
        {
            pendingDamage -= Time.deltaTime;
            if (pendingDamage <= 0f) ApplyDamage();
        }

        Transform player = PlayerHealth.Current != null ? PlayerHealth.Current.transform : null;
        float distToPlayer = player != null ? FlatDistance(transform.position, player.position) : float.PositiveInfinity;
        float playerFromSpawn = player != null ? FlatDistance(spawnPoint, player.position) : float.PositiveInfinity;

        switch (state)
        {
            case AIState.Idle:
                SetAnimSpeed(idleAnimSpeed);
                if (distToPlayer <= aggroRadius && playerFromSpawn <= chaseMaxDistance)
                    state = AIState.Chase;
                break;
            case AIState.Chase:
                if (player == null || playerFromSpawn > chaseMaxDistance || FlatDistance(spawnPoint, transform.position) > chaseMaxDistance)
                {
                    state = AIState.Return;
                    break;
                }
                if (distToPlayer <= attackRange)
                {
                    EnterAttack(player);
                    break;
                }
                SetAnimSpeed(runAnimSpeed);
                MoveTowards(player.position, runSpeed);
                break;

            case AIState.Return:
                if (distToPlayer <= aggroRadius && playerFromSpawn <= chaseMaxDistance)
                {
                    state = AIState.Chase;
                    break;
                }
                if (FlatDistance(spawnPoint, transform.position) <= ReachSpawnDistance)
                {
                    state = AIState.Idle;
                    break;
                }
                SetAnimSpeed(walkAnimSpeed);
                MoveTowards(spawnPoint, walkSpeed);
                break;

            case AIState.Attack:
                if (player != null) FaceTowards(player.position - transform.position);
                // Скорость для перехода Attack -> Run/Idle по завершении клипа (Exit Time 0.9).
                bool stillHunting = player != null && playerFromSpawn <= chaseMaxDistance;
                SetAnimSpeed(stillHunting ? runAnimSpeed : idleAnimSpeed);
                if (Time.time >= nextAttackTime)
                {
                    if (player != null && distToPlayer <= attackRange) TriggerAttack();
                    else if (player != null && distToPlayer <= aggroRadius && playerFromSpawn <= chaseMaxDistance) state = AIState.Chase;
                    else state = AIState.Return;
                }
                break;
        }

        // Зацикленный звук: в покое/патруле — бульканье, в погоне/атаке — рёв.
        UpdateMonsterAudio(state == AIState.Chase || state == AIState.Attack);
    }

    void UpdateMonsterAudio(bool aggro)
    {
        if (audioSource == null) return;
        if (aggro == audioAggro && audioSource.isPlaying) return;

        audioAggro = aggro;
        AudioClip target = aggro ? aggroRoarClip : idleGurgleClip;
        if (target == null)
        {
            audioSource.Stop();
            return;
        }
        if (audioSource.clip != target) audioSource.clip = target;
        if (!audioSource.isPlaying) audioSource.Play();
    }

    void EnterAttack(Transform player)
    {
        state = AIState.Attack;
        Stop();
        FaceTowards(player.position - transform.position);
        TriggerAttack();
    }

    void TriggerAttack()
    {
        nextAttackTime = Time.time + attackCooldown;
        pendingDamage = damageDelay;
        if (animator != null) animator.SetTrigger("Attack");
    }

    void ApplyDamage()
    {
        Transform player = PlayerHealth.Current != null ? PlayerHealth.Current.transform : null;
        if (player != null && FlatDistance(transform.position, player.position) <= attackRange)
            PlayerHealth.Current.TakeDamage(attackDamage, "Мини-монстр");
    }

    void MoveTowards(Vector3 target, float speed)
    {
        Vector3 direction = target - transform.position;
        direction.y = 0f;
        if (direction.sqrMagnitude < 0.0001f) return;

        if (useNavMesh && agent != null && agent.enabled)
        {
            agent.isStopped = false;
            agent.speed = speed;
            agent.SetDestination(target);
            return;
        }

        FaceTowards(direction);
        ManualMove(direction.normalized * (speed * Time.deltaTime));
    }

    void Stop()
    {
        if (useNavMesh && agent != null && agent.enabled) agent.isStopped = true;
    }

    // Движение по земле без NavMesh: CharacterController, если есть, иначе трансформ с гравитацией.
    void ManualMove(Vector3 horizontalStep)
    {
        if (controller != null && controller.enabled)
        {
            Vector3 velocity = horizontalStep / Mathf.Max(Time.deltaTime, 0.00001f);
            if (controller.isGrounded) verticalVelocity = 0f;
            else verticalVelocity -= gravity * Time.deltaTime;
            velocity.y = verticalVelocity;
            controller.Move(velocity * Time.deltaTime);
            return;
        }

        Vector3 position = transform.position + horizontalStep;
        RaycastHit hit;
        if (Physics.Raycast(position + Vector3.up * GroundProbeUp, Vector3.down, out hit,
                            GroundProbeUp + GroundProbeDown, groundMask, QueryTriggerInteraction.Ignore))
        {
            verticalVelocity = 0f;
            position.y = hit.point.y;
        }
        else
        {
            verticalVelocity -= gravity * Time.deltaTime;
            position.y += verticalVelocity * Time.deltaTime;
        }
        transform.position = position;
    }

    void FaceTowards(Vector3 flatDirection)
    {
        flatDirection.y = 0f;
        if (flatDirection.sqrMagnitude < 0.0001f) return;
        Quaternion targetRotation = Quaternion.LookRotation(flatDirection.normalized);
        transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, turnSpeed * Time.deltaTime);
    }

    void SetAnimSpeed(float value)
    {
        if (animator == null || Mathf.Approximately(currentAnimSpeed, value)) return;
        currentAnimSpeed = value;
        animator.SetFloat("Speed", value);
    }

    static float FlatDistance(Vector3 a, Vector3 b)
    {
        Vector3 d = a - b;
        d.y = 0f;
        return d.magnitude;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, aggroRadius);
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, attackRange);
    }
}
