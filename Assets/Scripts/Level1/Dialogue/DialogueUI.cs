using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed class DialogueChoice
{
    public string label;
    public int next;
}

public sealed class DialogueNode
{
    public string speaker;
    public string text;
    public int next = -1;
    public DialogueChoice[] choices = new DialogueChoice[0];
}

// Тёмное диалоговое окно: печатает реплики, даёт выбрать ответ, ждёт «Продолжить».
// UI строится в рантайме, поэтому не требует ручной настройки в сцене.
public sealed class DialogueUI : MonoBehaviour
{
    const float TypeSpeed = 42f;

    static DialogueUI instance;

    Canvas canvas;
    CanvasGroup group;
    Text speakerText;
    Text bodyText;
    Text hintText;
    Button[] choiceButtons;
    Text[] choiceLabels;

    DialogueNode[] nodes;
    Action onFinished;
    int current = -1;
    float visible;
    bool active;
    bool isTyping;
    bool clickGuard;

    public static DialogueUI Ensure()
    {
        if (instance != null) return instance;
        var go = new GameObject("DialogueUI");
        return go.AddComponent<DialogueUI>();
    }

    void Awake()
    {
        instance = this;
        BuildUI();
        group.alpha = 0f;
        group.gameObject.SetActive(false);
    }

    void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    public void Open(DialogueNode[] script, Action finished)
    {
        if (active) return;
        active = true;
        nodes = script;
        onFinished = finished;
        PlayerController.InputLocked = true;
        group.gameObject.SetActive(true);
        group.alpha = 1f;
        ShowNode(0);
    }

    void Update()
    {
        if (!active) return;

        bool advance = Pressed(KeyCode.Space) || Pressed(KeyCode.Return) || Pressed(KeyCode.KeypadEnter) || Pressed(KeyCode.Mouse0);
        var node = nodes[current];

        // Этап 1: текст ещё печатается. Первое нажатие только допечатывает реплику целиком,
        // переход к следующей на этом же нажатии невозможен — выходим из Update.
        if (isTyping)
        {
            if (Pressed(KeyCode.Mouse0)) clickGuard = true;
            visible = Mathf.Min(node.text.Length, visible + TypeSpeed * Time.unscaledDeltaTime);
            bodyText.text = node.text.Substring(0, (int)visible);
            if (visible >= node.text.Length)
            {
                isTyping = false;
                ShowChoicesOrHint(node);
            }
            else if (advance)
            {
                CompleteTyping(node);
            }
            return;
        }

        // Этап 2: реплика полностью на экране. Новое нажатие — выбор или переход дальше.
        if (Pressed(KeyCode.Mouse0)) clickGuard = false;

        if (node.choices.Length > 0)
        {
            for (int i = 0; i < node.choices.Length && i < 3; i++)
            {
                if (Pressed(KeyCode.Alpha1 + i) || Pressed(KeyCode.Keypad1 + i))
                {
                    Choose(i);
                    return;
                }
            }
            return;
        }

        if (advance) Advance(node);
    }

    void ShowNode(int index)
    {
        if (index < 0)
        {
            Close();
            return;
        }
        current = index;
        var node = nodes[current];
        speakerText.text = node.speaker;
        bodyText.text = "";
        visible = 0f;
        isTyping = true;
        HideChoices();
        hintText.text = "Space / Enter / клик — пропустить";
    }

    // Досрочно завершает печать текущей реплики: текст показывается целиком,
    // но переход к следующей реплике НЕ происходит.
    void CompleteTyping(DialogueNode node)
    {
        isTyping = false;
        visible = node.text.Length;
        bodyText.text = node.text;
        ShowChoicesOrHint(node);
    }

    void ShowChoicesOrHint(DialogueNode node)
    {
        if (node.choices.Length == 0)
        {
            hintText.text = "Space / Enter / клик — Продолжить";
            return;
        }
        hintText.text = "1–3 / клик — Выбрать реплику";
        for (int i = 0; i < choiceButtons.Length; i++)
        {
            bool show = i < node.choices.Length;
            choiceButtons[i].gameObject.SetActive(show);
            if (show) choiceLabels[i].text = (i + 1) + ". " + node.choices[i].label;
        }
    }

    void HideChoices()
    {
        foreach (Button b in choiceButtons) b.gameObject.SetActive(false);
    }

    void Choose(int index)
    {
        var node = nodes[current];
        if (index < 0 || index >= node.choices.Length) return;
        ShowNode(node.choices[index].next);
    }

    // Клик по кнопке выбора работает по той же двухэтапной схеме:
    // пока реплика печатается — клик только допечатывает текст и поглощается
    // (clickGuard не даёт одному физическому клику сработать дважды за кадр/нажатие).
    void OnChoiceClicked(int index)
    {
        if (!active) return;
        var node = nodes[current];
        if (isTyping)
        {
            CompleteTyping(node);
            return;
        }
        if (clickGuard)
        {
            clickGuard = false;
            return;
        }
        Choose(index);
    }

    void Advance(DialogueNode node)
    {
        ShowNode(node.next);
    }

    void Close()
    {
        active = false;
        isTyping = false;
        clickGuard = false;
        group.alpha = 0f;
        group.gameObject.SetActive(false);
        PlayerController.InputLocked = false;
        Action done = onFinished;
        onFinished = null;
        done?.Invoke();
    }

    static bool Pressed(KeyCode key)
    {
        return Input.GetKeyDown(key);
    }

    void BuildUI()
    {
        if (FindFirstObjectByType<EventSystem>() == null)
        {
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        }

        var canvasGo = new GameObject("DialogueCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasGo.transform.SetParent(transform, false);
        canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 50;
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        group = canvasGo.AddComponent<CanvasGroup>();

        var dim = NewRect("Dim", canvasGo.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        var dimImg = dim.gameObject.AddComponent<Image>();
        dimImg.sprite = ProceduralUIArt.Rounded;
        dimImg.color = new Color(0f, 0f, 0f, 0.25f);
        dimImg.raycastTarget = false;

        var panel = NewRect("Panel", canvasGo.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 40f), new Vector2(1200f, 400f));
        var bg = panel.gameObject.AddComponent<Image>();
        bg.sprite = ProceduralUIArt.Rounded;
        bg.type = Image.Type.Sliced;
        bg.color = new Color(0.03f, 0.03f, 0.045f, 0.9f);
        var outline = panel.gameObject.AddComponent<Outline>();
        outline.effectColor = new Color(0.91f, 0.82f, 0.56f, 0.4f);
        outline.effectDistance = new Vector2(2f, -2f);

        var gold = new Color(0.91f, 0.82f, 0.56f);
        speakerText = MakeText(panel, "Speaker", new Vector2(40f, -24f), new Vector2(700f, 40f), 28, gold, FontStyle.Bold);
        bodyText = MakeText(panel, "Body", new Vector2(40f, -72f), new Vector2(1120f, 120f), 26, new Color(0.9f, 0.87f, 0.8f), FontStyle.Normal);
        hintText = MakeText(panel, "Hint", new Vector2(40f, -372f), new Vector2(1120f, 26f), 18, new Color(0.55f, 0.55f, 0.62f), FontStyle.Normal);

        choiceButtons = new Button[3];
        choiceLabels = new Text[3];
        for (int i = 0; i < 3; i++)
        {
            var btnRect = NewRect("Choice" + (i + 1), panel, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -200f - i * 52f), new Vector2(980f, 44f));
            var img = btnRect.gameObject.AddComponent<Image>();
            img.sprite = ProceduralUIArt.Rounded;
            img.type = Image.Type.Sliced;
            img.color = new Color(0.12f, 0.1f, 0.08f, 0.95f);
            var btn = btnRect.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            var colors = btn.colors;
            colors.highlightedColor = new Color(0.35f, 0.25f, 0.1f, 1f);
            colors.pressedColor = new Color(0.5f, 0.35f, 0.12f, 1f);
            btn.colors = colors;
            int index = i;
            btn.onClick.AddListener(() => OnChoiceClicked(index));
            choiceButtons[i] = btn;
            choiceLabels[i] = MakeText(btnRect, "Label", Vector2.zero, Vector2.zero, 24, new Color(1f, 0.9f, 0.6f), FontStyle.Normal);
            choiceLabels[i].alignment = TextAnchor.MiddleLeft;
            var labelRect = choiceLabels[i].rectTransform;
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.pivot = new Vector2(0.5f, 0.5f);
            labelRect.offsetMin = new Vector2(24f, 0f);
            labelRect.offsetMax = new Vector2(-24f, 0f);
            btn.gameObject.SetActive(false);
        }
    }

    static RectTransform NewRect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.pivot = new Vector2(anchorMin.x, anchorMin.y);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        return rt;
    }

    static Text MakeText(RectTransform parent, string name, Vector2 pos, Vector2 size, int fontSize, Color color, FontStyle style)
    {
        var rt = NewRect(name, parent, new Vector2(0f, 1f), new Vector2(0f, 1f), pos, size);
        var t = rt.gameObject.AddComponent<Text>();
        t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.fontSize = fontSize;
        t.color = color;
        t.fontStyle = style;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        return t;
    }
}
