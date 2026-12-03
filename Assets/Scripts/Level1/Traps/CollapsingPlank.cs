using UnityEngine;

// Доска деревянного моста: после того как игрок наступил, доска трясётся и обрушивается.
// Через некоторое время восстанавливается на место, если на ней никого нет.
public sealed class CollapsingPlank : MonoBehaviour
{
    enum State { Intact, Shaking, Falling, Gone, Restoring }

    public Vector3 size = new Vector3(2.4f, 2f, 3.4f);
    public float shakeTime = 0.8f;
    public float fallTime = 1.2f;
    public float fallDistance = 9f;
    public float restoreDelay = 6f;
    public float restoreTime = 1.6f;
    public Collider solid;

    State state;
    float timer;
    Vector3 startPos;
    Quaternion startRot;

    void Start()
    {
        startPos = transform.localPosition;
        startRot = transform.localRotation;
    }

    void Update()
    {
        PlayerHealth player = PlayerHealth.Current;
        timer += Time.deltaTime;

        switch (state)
        {
            case State.Intact:
                if (player != null && LevelZones.InBox(transform, player.transform.position, size))
                {
                    Go(State.Shaking);
                }
                break;

            case State.Shaking:
                transform.localRotation = startRot * Quaternion.Euler(Mathf.Sin(Time.time * 50f) * 1.5f, 0f, 0f);
                if (timer >= shakeTime)
                {
                    Go(State.Falling);
                    if (solid != null) solid.enabled = false;
                }
                break;

            case State.Falling:
            {
                float k = Mathf.Clamp01(timer / fallTime);
                float e = k * k;
                transform.localPosition = startPos + Vector3.down * (fallDistance * e);
                transform.localRotation = startRot * Quaternion.Euler(60f * e, 0f, 0f);
                if (k >= 1f) Go(State.Gone);
                break;
            }

            case State.Gone:
                if (timer >= restoreDelay) Go(State.Restoring);
                break;

            case State.Restoring:
            {
                bool occupied = player != null && LevelZones.InBox(transform, player.transform.position, size);
                if (occupied)
                {
                    timer = 0f;
                    break;
                }
                float k = Mathf.Clamp01(timer / restoreTime);
                float e = 1f - Mathf.Pow(1f - k, 3f);
                Vector3 fallen = startPos + Vector3.down * fallDistance;
                transform.localPosition = Vector3.Lerp(fallen, startPos, e);
                transform.localRotation = Quaternion.Slerp(startRot * Quaternion.Euler(60f, 0f, 0f), startRot, e);
                if (k >= 1f)
                {
                    transform.localPosition = startPos;
                    transform.localRotation = startRot;
                    if (solid != null) solid.enabled = true;
                    Go(State.Intact);
                }
                break;
            }
        }
    }

    void Go(State next)
    {
        state = next;
        timer = 0f;
    }
}
