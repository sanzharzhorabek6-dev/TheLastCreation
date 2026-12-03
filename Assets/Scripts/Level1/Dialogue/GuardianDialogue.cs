using UnityEngine;
using UnityEngine.Events;

// Хранитель подземелья: поднимается из камня, когда игрок подходит к артефакту,
// и один раз запускает диалог с выбором реплик.
public sealed class GuardianDialogue : MonoBehaviour
{
    enum State { Waiting, Rising, Talking, Done }

    const int Root = 0;
    const int Q1 = 1, Q1A = 2, Q1B = 3;
    const int Q2 = 4, Q2A = 5, Q2B = 6;
    const int Q3 = 7, Q3A = 8, Q3B = 9;
    const int Final = 10;

    public Transform guardianRoot;
    public Transform artifact;
    public Renderer eyeRenderer;
    public float triggerRadius = 6f;
    public float riseDepth = 4f;
    public float riseTime = 2.5f;
    public UnityEvent onDialogueFinished;

    State state;
    float timer;
    float baseY;
    Vector3 basePos;
    MaterialPropertyBlock block;

    void Awake()
    {
        block = new MaterialPropertyBlock();
    }

    void Start()
    {
        basePos = guardianRoot.position;
        baseY = basePos.y;
        guardianRoot.position = basePos + Vector3.down * riseDepth;
        SetEyes(0f);
    }

    void Update()
    {
        switch (state)
        {
            case State.Waiting:
            {
                PlayerHealth player = PlayerHealth.Current;
                if (player == null) return;
                Vector3 d = player.transform.position - artifact.position;
                d.y = 0f;
                if (d.magnitude > triggerRadius) return;
                state = State.Rising;
                timer = 0f;
                break;
            }

            case State.Rising:
            {
                timer += Time.deltaTime;
                float k = Mathf.Clamp01(timer / riseTime);
                float e = 1f - Mathf.Pow(1f - k, 3f);
                guardianRoot.position = basePos + Vector3.down * (riseDepth * (1f - e));
                SetEyes(e);
                if (k >= 1f)
                {
                    state = State.Talking;
                    DialogueUI.Ensure().Open(BuildScript(), OnDialogueFinished);
                }
                break;
            }
        }
    }

    void OnDialogueFinished()
    {
        state = State.Done;
        Debug.Log("[Level1] Диалог с Хранителем завершён.");
        onDialogueFinished?.Invoke();
        ArtifactTransition.SendToNextLevel();
    }

    void SetEyes(float strength)
    {
        if (eyeRenderer == null) return;
        eyeRenderer.GetPropertyBlock(block);
        block.SetColor("_EmissionColor", new Color(1f, 0.6f, 0.25f) * (0.3f + 2.2f * strength));
        eyeRenderer.SetPropertyBlock(block);
    }

    static DialogueNode[] BuildScript()
    {
        const string speaker = "Хранитель подземелья";
        return new[]
        {
            new DialogueNode { speaker = speaker,
                text = "Ты дошёл до сердца камня. Но сердце не бьётся для каждого. Артефакт подчинится лишь достойному.",
                choices = new[]
                {
                    new DialogueChoice { label = "Что значит — достойному?", next = Q1 },
                    new DialogueChoice { label = "Я пришёл забрать его.", next = Q2 },
                    new DialogueChoice { label = "Кто ты, чтобы судить меня?", next = Q3 }
                } },
            new DialogueNode { speaker = speaker,
                text = "Достойный — не тот, чья рука крепка. Камень помнит: что тяжелее — корона на голове или вина в сердце?",
                choices = new[]
                {
                    new DialogueChoice { label = "Вина. От неё не скрыться.", next = Q1A },
                    new DialogueChoice { label = "Корона. Власть ломает даже сильных.", next = Q1B }
                } },
            new DialogueNode { speaker = speaker,
                text = "Ты несёшь свой груз, не называя его чужим. Это уже больше, чем умеют многие. Но признать тьму — ещё не значит победить её.",
                next = Final },
            new DialogueNode { speaker = speaker,
                text = "Ты увидел цепь под золотом. Но тот, кто боится власти, порой лишь боится увидеть собственное лицо в зеркале.",
                next = Final },
            new DialogueNode { speaker = speaker,
                text = "Забрать? Пепел тоже забирает всё, чего касается. Скажи: если сила исполнит любое твоё желание, какое желание ты первым запретишь себе?",
                choices = new[]
                {
                    new DialogueChoice { label = "Не стану отвечать силой на каждую обиду.", next = Q2A },
                    new DialogueChoice { label = "Я сам решу, что мне можно.", next = Q2B }
                } },
            new DialogueNode { speaker = speaker,
                text = "Тогда ты знаешь цену сдержанности. Но помни: самый тихий шаг к бездне тоже оставляет след.",
                next = Final },
            new DialogueNode { speaker = speaker,
                text = "Так говорят те, кто ещё не встретил желания, которому не смог отказать.",
                next = Final },
            new DialogueNode { speaker = speaker,
                text = "Я — голос тех, кто коснулся камня и был им забыт. Скажи, путник: если никто не увидит твоего поступка, останется ли он твоим выбором?",
                choices = new[]
                {
                    new DialogueChoice { label = "Да. Свидетель мне не нужен.", next = Q3A },
                    new DialogueChoice { label = "Не знаю. Я ещё ищу ответ.", next = Q3B }
                } },
            new DialogueNode { speaker = speaker,
                text = "Тогда камень услышал тебя. Не путай тишину вокруг с отсутствием суда.",
                next = Final },
            new DialogueNode { speaker = speaker,
                text = "Ищущий ещё не потерян. Но путь не обещает, что ответ тебе понравится.",
                next = Final },
            new DialogueNode { speaker = speaker,
                text = "Я не назову тебя достойным. Камень сам решит, кому подчиниться. Подойди — и узнай, что именно привело тебя сюда.",
                next = -1 }
        };
    }
}
