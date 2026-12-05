using UnityEngine;

// Здоровье игрока и возврат к последнему чекпоинту при смерти или падении в пропасть.
[RequireComponent(typeof(CharacterController))]
public sealed class PlayerHealth : MonoBehaviour
{
    public static PlayerHealth Current { get; private set; }

    public float maxHealth = 100f;
    public float hitCooldown = 0.6f;
    public float fallLimitY = -12f;

    public float Health { get; private set; }

    public static bool HudHidden;


    CharacterController controller;
    Vector3 respawnPosition;
    float respawnYaw;
    float lastHitTime = -10f;
    float flash;
    string notice = "";
    float noticeTimer;

    void Awake()
    {
        Current = this;
        controller = GetComponent<CharacterController>();
        Health = maxHealth;
        respawnPosition = transform.position;
        respawnYaw = transform.eulerAngles.y;
    }

    void OnDestroy()
    {
        if (Current == this) Current = null;
    }

    void Update()
    {
        flash = Mathf.MoveTowards(flash, 0f, Time.deltaTime * 2.5f);
        noticeTimer -= Time.deltaTime;
        if (transform.position.y < fallLimitY) Die("Вы сорвались в пропасть");
    }

    public void SetCheckpoint(Vector3 position, float yaw)
    {
        respawnPosition = position;
        respawnYaw = yaw;
        // Уведомление «Чекпоинт» на экране убрано: сохранение точки возрождения работает без изменений.
        // Notice("Чекпоинт");
    }

    public void Notice(string text)
    {
        notice = text;
        noticeTimer = 2f;
    }

    public void TakeDamage(float amount, string reason)
    {
        if (Health <= 0f || Time.time - lastHitTime < hitCooldown) return;
        lastHitTime = Time.time;
        Health = Mathf.Max(0f, Health - amount);
        flash = 1f;
        if (Health <= 0f) Die(reason);
    }

    void Die(string reason)
    {
        controller.enabled = false;
        transform.SetPositionAndRotation(respawnPosition, Quaternion.Euler(0f, respawnYaw, 0f));
        controller.enabled = true;
        GetComponent<PlayerController>()?.ResetMotion();
        Health = maxHealth;
        flash = 1f;
        Notice(reason + " — возврат к чекпоинту");
    }

    void OnGUI()
    {
        // Полоску здоровья рисует PlayerHUD; старую текстовую метку скрываем через HudHidden.
        if (!HudHidden)
        {
            GUI.Label(new Rect(20f, 20f, 300f, 24f), "Здоровье: " + Mathf.CeilToInt(Health) + " / " + Mathf.CeilToInt(maxHealth));
        }
        if (flash > 0f)
        {
            GUI.color = new Color(0.6f, 0f, 0f, flash * 0.35f);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = Color.white;
        }
        if (noticeTimer > 0f)
        {
            var style = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 22 };
            GUI.Label(new Rect(Screen.width * 0.5f - 300f, Screen.height * 0.18f, 600f, 40f), notice, style);
        }
    }
}
