using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Внутриигровой HUD игрока: полоска здоровья (данные из PlayerHealth) и окно
// «Справочник управления» в стиле главного меню (MenuPanel / MenuButton).
// Сам строит Overlay Canvas при старте — вручную собирать UI не нужно.
// Вешается на игрока или любой объект сцены уровня.
public sealed class PlayerHUD : MonoBehaviour
{
    [Header("Клавиши")]
    [Tooltip("Клавиша открытия/закрытия справочника управления.")]
    public KeyCode toggleHelpKey = KeyCode.H;

    [Header("Шрифты (можно назначить Cormorant Garamond / Cinzel Decorative)")]
    public Font titleFont; // шрифт заголовков (Cinzel Decorative).
    public Font uiFont;    // шрифт текста с кириллицей (Cormorant Garamond).

    [Header("Полоска здоровья")]
    public Vector2 barSize = new Vector2(430f, 74f);
    public Vector2 barOffset = new Vector2(28f, 26f);
    [Tooltip("Скорость плавного дотягивания полосы до реального здоровья (HP/сек).")]
    public float barLerpSpeed = 60f;

    [Header("Палитра Dark Fantasy (как в главном меню)")]
    public Color charcoal = HexColor(0x0D0C0E);       // обсидиановая подложка.
    public Color gold = HexColor(0xC8A25C);          // бронзовая рамка.
    public Color goldBright = HexColor(0xE5C585);     // золотые заголовки и значения.
    public Color parchment = HexColor(0xEAE2D3);      // основной текст.
    public Color crimson = HexColor(0x6E262B);        // багровый акцент.
    [Tooltip("Цвет полосы заполнения здоровья (багрово-рубиновый).")]
    public Color rubyFill = new Color(0.58f, 0.18f, 0.20f, 1f); // ~#942F33.

    // --- состояние ---
    RectTransform fillRect;
    Text healthValueText;
    float displayedHealth = -1f;
    GameObject helpWindow;
    bool helpOpen;
    // Чужой лок ввода (диалог/минига могли выставить InputLocked до открытия
    // справочника) — при закрытии возвращаем именно его, а не false.
    bool savedInputLocked;

    // --- адаптация к экрану ---
    Canvas hudCanvas;
    RectTransform safeRoot;        // контейнер с отступами Safe Area (вырезы, чёрные полосы).
    RectTransform healthBarRoot;  // полоска здоровья — ширина подгоняется под экран.
    RectTransform helpButtonRoot; // кнопка справочника — ширина подгоняется под экран.
    RectTransform helpPanelRoot;  // панель справочника — масштабируется, чтобы влезть целиком.
    int lastScreenW, lastScreenH;
    Rect lastSafeArea;
    float lastScaleFactor = -1f;

    static readonly Color ParchmentDim = new Color(0.68f, 0.64f, 0.56f, 0.9f);

    void Start()
    {
        // Статические timeScale/InputLocked переживают загрузку сцены: если
        // предыдущая сцена умерла на паузе (справочник был открыт при переходе),
        // новая сцена «зависала». Здесь страховка — свежая сцена не может быть на паузе.
        if (Time.timeScale == 0f) Time.timeScale = 1f;

        // Прячем старую текстовую полоску OnGUI в PlayerHealth, чтобы не было дублей.
        PlayerHealth.HudHidden = true;
        BuildCanvas();
        displayedHealth = -1f;
    }

    void OnDisable()
    {
        // Выгрузка сцены (или отключение компонента): снимаем паузу ДО того,
        // как Unity начнёт разрушать объекты. Раньше восстановление сидело в
        // OnDestroy и зависело от helpWindow, который мог быть уничтожен первым, —
        // тогда timeScale = 0 и InputLocked утекали в следующую сцену и замораживали её.
        if (helpOpen) RestoreGameplay();
    }

    void OnDestroy()
    {
        if (helpOpen) RestoreGameplay();
        if (PlayerHealth.Current == null) PlayerHealth.HudHidden = false;
    }

    void Update()
    {
        UpdateHealthBar();

        // Адаптация к экрану: пересчитываем при смене разрешения, Safe Area
        // (поворот экрана, вырезы/чёрные полосы) или масштаба CanvasScaler
        // (он выставляет scaleFactor не сразу после создания канваса).
        if (Screen.width != lastScreenW || Screen.height != lastScreenH ||
            Screen.safeArea != lastSafeArea ||
            (hudCanvas != null && hudCanvas.scaleFactor != lastScaleFactor))
            ApplyScreenFit();

        // ESC может принадлежать другому полноэкранному UI (мини-игра двери, панель
        // подсказок): не открываем справочник тем же нажатием — иначе после закрытия
        // мини-игры игра зависала на паузе (timeScale 0 + InputLocked). Если справочник
        // уже открыт, ESC по-прежнему закрывает его.
        bool escapeTakenByOtherUI =
            FourSeals.Door1Interaction.AnyMinigameOpen ||
            FourSeals.Door1Interaction.LastEscapeHandledFrame == Time.frameCount ||
            FourSeals.ClueUI.LastEscapeHandledFrame == Time.frameCount;
        if (Input.GetKeyDown(toggleHelpKey) ||
            (Input.GetKeyDown(KeyCode.Escape) && (helpOpen || !escapeTakenByOtherUI)))
            SetHelpOpen(!helpOpen);
    }

    // ---------------- Полоска здоровья ----------------

    void UpdateHealthBar()
    {
        var health = PlayerHealth.Current;
        if (health == null) return;

        float target = health.Health;
        if (displayedHealth < 0f) displayedHealth = target; // первое появление — без анимации.
        displayedHealth = Mathf.MoveTowards(displayedHealth, target, barLerpSpeed * Time.deltaTime);

        float ratio = Mathf.Clamp01(displayedHealth / Mathf.Max(1f, health.maxHealth));
        if (fillRect != null) fillRect.anchorMax = new Vector2(ratio, 1f);

        if (healthValueText != null)
            healthValueText.text = Mathf.CeilToInt(displayedHealth) + " / " + Mathf.CeilToInt(health.maxHealth);
    }

    // ---------------- Справочник управления ----------------

    void SetHelpOpen(bool open)
    {
        if (helpWindow != null) helpWindow.SetActive(open);
        if (open)
        {
            // Пауза, свободный курсор и блокировка поворота камеры (ThirdPersonCamera
            // ориентируется на PlayerController.InputLocked) и ввода игрока.
            helpOpen = true;
            savedInputLocked = PlayerController.InputLocked;
            Time.timeScale = 0f;
            PlayerController.InputLocked = true;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
        else
        {
            RestoreGameplay();
        }
    }

    // Снимает паузу и возвращает ровно то состояние ввода, что было до справочника
    // (диалог/минига могли держать InputLocked — не сбиваем его).
    void RestoreGameplay()
    {
        helpOpen = false;
        Time.timeScale = 1f;
        PlayerController.InputLocked = savedInputLocked;
        Cursor.lockState = savedInputLocked ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = savedInputLocked;
    }

    // ---------------- Построение UI ----------------

    void BuildCanvas()
    {
        // Пересборка не должна плодить дубликаты канваса.
        Canvas existing = GameObject.Find("PlayerHUDCanvas") ? GameObject.Find("PlayerHUDCanvas").GetComponent<Canvas>() : null;
        if (existing != null)
        {
            hudCanvas = existing;
            var root = existing.transform.Find("SafeRoot");
            safeRoot = root ? (RectTransform)root : null;
            var hw = existing.transform.Find("SafeRoot/HelpWindow");
            helpWindow = hw ? hw.gameObject : null;
            var panel = existing.transform.Find("SafeRoot/HelpWindow/Panel");
            helpPanelRoot = panel ? (RectTransform)panel : null;
            var bar = existing.transform.Find("SafeRoot/HealthBar");
            healthBarRoot = bar ? (RectTransform)bar : null;
            var btn = existing.transform.Find("SafeRoot/HelpButton");
            helpButtonRoot = btn ? (RectTransform)btn : null;
            var fill = existing.transform.Find("SafeRoot/HealthBar/FillArea/Fill");
            fillRect = fill ? (RectTransform)fill : null;
            var value = existing.transform.Find("SafeRoot/HealthBar/Value");
            healthValueText = value ? value.GetComponent<Text>() : null;
            ApplyScreenFit();
            return;
        }

        if (FindObjectOfType<EventSystem>() == null)
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

        var canvasGo = new GameObject("PlayerHUDCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        hudCanvas = canvas;

        // Контейнер на весь экран: к его отступам применяется Safe Area,
        // все элементы HUD — дети, поэтому сами не считают вырезы.
        safeRoot = StretchRect("SafeRoot", canvasGo.transform);

        BuildHealthBar(safeRoot);
        BuildHelpButton(safeRoot);
        BuildHelpWindow(safeRoot);
        ApplyScreenFit();
    }

    // Пересчёт отступов Safe Area и подгонка размеров под текущий экран.
    // Вызывается при постройке UI и при каждом изменении разрешения/Safe Area.
    void ApplyScreenFit()
    {
        lastScreenW = Screen.width;
        lastScreenH = Screen.height;
        lastSafeArea = Screen.safeArea;
        if (hudCanvas == null || safeRoot == null) return;
        lastScaleFactor = hudCanvas.scaleFactor;

        // Safe Area задана в физических пикселях — переводим в юниты канваса.
        float scale = Mathf.Max(hudCanvas.scaleFactor, 0.0001f);
        Rect safe = Screen.safeArea;
        safeRoot.offsetMin = new Vector2(safe.xMin / scale, (Screen.height - safe.yMax) / scale);
        safeRoot.offsetMax = new Vector2(-(Screen.width - safe.xMax) / scale, -safe.yMin / scale);

        float availW = Mathf.Max(safeRoot.rect.width, 100f);
        float availH = Mathf.Max(safeRoot.rect.height, 100f);

        // Полоска здоровья: на узких экранах не шире 55% доступной ширины.
        if (healthBarRoot != null)
        {
            float w = Mathf.Clamp(barSize.x, 180f, availW * 0.55f);
            healthBarRoot.sizeDelta = new Vector2(w, barSize.y);
        }

        // Кнопка справочника: не шире 45% доступной ширины (на узких экранах).
        if (helpButtonRoot != null)
        {
            float w = Mathf.Clamp(340f, 120f, availW * 0.45f);
            helpButtonRoot.sizeDelta = new Vector2(w, 56f);
        }

        // Панель справочника: если не влезает целиком (с запасом 8%) — уменьшаем
        // масштабом, содержимое сжимается пропорционально и остаётся по центру.
        if (helpPanelRoot != null)
        {
            float fit = Mathf.Min(
                1f,
                availW * 0.92f / Mathf.Max(helpPanelRoot.sizeDelta.x, 1f),
                availH * 0.92f / Mathf.Max(helpPanelRoot.sizeDelta.y, 1f));
            helpPanelRoot.localScale = Vector3.one * Mathf.Max(fit, 0.35f);
        }
    }

    // Полоска здоровья в левом верхнем углу: обсидиановая плита с бронзовой рамкой,
    // багрово-рубиновая полоса и числовое значение (как текст «100 / 100»).
    void BuildHealthBar(Transform canvasT)
    {
        var root = NewRect("HealthBar", canvasT, new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(barOffset.x, -barOffset.y), barSize);
        healthBarRoot = root;

        var plate = MakeImage(root, new Color(charcoal.r, charcoal.g, charcoal.b, 0.92f));
        plate.sprite = ProceduralUIArt.Rounded;
        AddOutline(root, new Color(gold.r, gold.g, gold.b, 0.35f), new Vector2(2f, -2f));

        MakeText(NewRect("Title", root, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(18f, -8f), new Vector2(200f, 22f)),
            "ЗДОРОВЬЕ", 16, ParchmentDim, TextAnchor.LowerLeft, FontStyle.Bold);

        healthValueText = MakeText(NewRect("Value", root, new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-18f, -8f), new Vector2(170f, 22f)),
            "", 18, goldBright, TextAnchor.LowerRight, FontStyle.Bold);

        // Трек растянут по ширине плиты — следует за адаптацией размера к экрану.
        var track = StretchRect("Track", root);
        track.anchorMin = new Vector2(0f, 0f);
        track.anchorMax = new Vector2(1f, 0f);
        track.offsetMin = new Vector2(18f, 14f);
        track.offsetMax = new Vector2(-18f, 30f);
        MakeImage(track, new Color(0.115f, 0.106f, 0.125f, 1f), false);

        var fillArea = StretchRect("FillArea", track);
        fillArea.offsetMin = new Vector2(2f, 2f);
        fillArea.offsetMax = new Vector2(-2f, -2f);
        fillRect = StretchRect("Fill", fillArea);
        fillRect.offsetMin = Vector2.zero;
        fillRect.offsetMax = Vector2.zero;
        fillRect.anchorMax = new Vector2(1f, 1f);
        var fillImg = MakeImage(fillRect, rubyFill, false);
        fillImg.raycastTarget = false;
    }

    // Кнопка [H] Управление в правом верхнем углу — та же стилистика, что у MenuButton.
    void BuildHelpButton(Transform canvasT)
    {
        string label = "[" + toggleHelpKey + "] УПРАВЛЕНИЕ";
        var mb = MakeMenuButton(canvasT, "HelpButton", label,
            new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-28f, -26f),
            new Vector2(340f, 56f), 20, TextAnchor.MiddleCenter, 6f);
        helpButtonRoot = (RectTransform)mb.transform;
        mb.Clickable.onClick.AddListener(() => SetHelpOpen(!helpOpen));
    }

    // Модальное окно «Справочник управления» в стиле MenuPanel:
    // полупрозрачный тёмный фон, золотой заголовок, орнамент-разделитель, список клавиш.
    void BuildHelpWindow(Transform canvasT)
    {
        var root = StretchRect("HelpWindow", canvasT);
        MakeImage(root, new Color(0.02f, 0.018f, 0.03f, 0.78f), false).raycastTarget = true;

        var panel = NewRect("Panel", root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            Vector2.zero, new Vector2(760f, 640f));
        helpPanelRoot = panel;
        var panelImg = MakeImage(panel, new Color(charcoal.r, charcoal.g, charcoal.b, 0.98f));
        panelImg.sprite = ProceduralUIArt.Rounded;
        AddOutline(panel, new Color(gold.r, gold.g, gold.b, 0.25f), new Vector2(2f, -2f));

        MakeText(NewRect("Title", panel, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -48f), new Vector2(600f, 60f)),
            "УПРАВЛЕНИЕ", 40, goldBright, TextAnchor.MiddleCenter, FontStyle.Bold, titleFont);

        MakeText(NewRect("Subtitle", panel, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -102f), new Vector2(600f, 30f)),
            "Справочник клавиш странника", 20, ParchmentDim, TextAnchor.MiddleCenter, FontStyle.Italic);

        MakeDivider(NewRect("Divider", panel, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0f, -146f), new Vector2(512f, 20f)));

        // Список клавиш: «плашка-клавиша» слева, описание справа.
        MakeKeyRow(panel, 0, "WASD", "Движение");
        MakeKeyRow(panel, 1, "SHIFT", "Бег");
        MakeKeyRow(panel, 2, "SPACE", "Прыжок / Карабканье");
        MakeKeyRow(panel, 3, "CTRL", "Присесть");
        MakeKeyRow(panel, 4, "E", "Взаимодействие");
        MakeKeyRow(panel, 5, "H", "Справочник");

        var close = MakeMenuButton(panel, "CloseButton", "ЗАКРЫТЬ",
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 36f),
            new Vector2(340f, 60f), 24, TextAnchor.MiddleCenter, 6f);
        close.Clickable.onClick.AddListener(() => SetHelpOpen(false));

        root.gameObject.SetActive(false);
        helpWindow = root.gameObject;
    }

    void MakeKeyRow(Transform panel, int index, string key, string description)
    {
        float y = -196f - index * 58f;

        // Плашка клавиши: тёмный багрянец, золотой текст, бронзовая рамка.
        var keyRt = NewRect("Key_" + key, panel, new Vector2(0.5f, 1f), new Vector2(1f, 0.5f),
            new Vector2(-250f, y), new Vector2(180f, 42f));
        var keyImg = MakeImage(keyRt, new Color(crimson.r, crimson.g, crimson.b, 0.9f));
        keyImg.sprite = ProceduralUIArt.Rounded;
        AddOutline(keyRt, new Color(gold.r, gold.g, gold.b, 0.4f), new Vector2(1.5f, -1.5f));
        MakeText(StretchRect("Text", keyRt), key, 20, goldBright, TextAnchor.MiddleCenter, FontStyle.Bold);

        MakeText(NewRect("Desc_" + key, panel, new Vector2(0.5f, 1f), new Vector2(0f, 0.5f),
                new Vector2(-140f, y), new Vector2(400f, 42f)),
            description, 24, parchment, TextAnchor.MiddleLeft);
    }

    // Орнамент-разделитель: две тонкие бронзовые линии с ромбом по центру.
    void MakeDivider(RectTransform rt)
    {
        var left = NewRect("LineL", rt, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f),
            new Vector2(8f, 0f), new Vector2(196f, 2f));
        MakeImage(left, new Color(gold.r, gold.g, gold.b, 0.55f), false);
        var right = NewRect("LineR", rt, new Vector2(1f, 0.5f), new Vector2(0f, 0.5f),
            new Vector2(-8f, 0f), new Vector2(196f, 2f));
        MakeImage(right, new Color(gold.r, gold.g, gold.b, 0.55f), false);

        var diamond = NewRect("Diamond", rt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            Vector2.zero, new Vector2(12f, 12f));
        diamond.localRotation = Quaternion.Euler(0f, 0f, 45f);
        MakeImage(diamond, goldBright, false);
    }

    // ---------------- Хелперы в стиле MainMenuSceneBuilder ----------------

    // Кнопка в стиле MenuButton: обсидиановая плашка, янтарное свечение при наведении,
    // багровый вертикальный акцент и пергаментный текст, занимающийся золотом.
    MenuButton MakeMenuButton(Transform parent, string name, string text, Vector2 anchor, Vector2 pivot,
        Vector2 pos, Vector2 size, int fontSize, TextAnchor align, float hoverShift)
    {
        var root = NewRect(name, parent, anchor, pivot, pos, size);
        var hit = MakeImage(root, new Color(0f, 0f, 0f, 0f), false);
        var button = root.gameObject.AddComponent<Button>();
        button.transition = Selectable.Transition.None;
        button.targetGraphic = hit;
        var group = root.gameObject.AddComponent<CanvasGroup>();

        var visual = StretchRect("Visual", root);
        var bg = MakeImage(visual, new Color(1f, 1f, 1f, 0.94f));
        bg.sprite = ProceduralUIArt.Rounded;

        // Мягкое янтарное свечение изнутри — проявляется при наведении.
        var glowRt = StretchRect("HoverGlow", visual);
        glowRt.offsetMin = new Vector2(10f, 6f);
        glowRt.offsetMax = new Vector2(-10f, -6f);
        var glow = MakeImage(glowRt, new Color(1f, 1f, 1f, 0f));
        glow.sprite = ProceduralUIArt.Rounded;

        // Приглушённый тёмно-багровый акцент слева.
        var accentRt = NewRect("Accent", visual, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
            Vector2.zero, new Vector2(3f, size.y * 0.6f));
        var accent = MakeImage(accentRt, crimson, false);

        var labelRt = StretchRect("Label", visual);
        labelRt.offsetMin = align == TextAnchor.MiddleLeft ? new Vector2(26f, 0f) : new Vector2(10f, 0f);
        labelRt.offsetMax = new Vector2(-16f, 0f);
        var label = MakeText(labelRt, text, fontSize, parchment, align, FontStyle.Bold);

        var mb = root.gameObject.AddComponent<MenuButton>();
        mb.visual = visual;
        mb.background = bg;
        mb.hoverGlow = glow;
        mb.accent = accent;
        mb.label = label;
        mb.group = group;
        mb.hoverShift = hoverShift;
        mb.idleColor = new Color(1f, 1f, 1f, 0.94f);
        mb.hoverColor = new Color(1f, 0.96f, 0.86f, 1f);
        mb.idleText = new Color(parchment.r, parchment.g, parchment.b, 0.95f);
        mb.hoverText = goldBright;
        mb.accentIdle = new Color(crimson.r, crimson.g, crimson.b, 0.9f);
        mb.glowColor = goldBright;
        mb.glowAlpha = 0.85f;
        return mb;
    }

    static Color HexColor(int rgb)
    {
        return new Color(
            ((rgb >> 16) & 0xFF) / 255f,
            ((rgb >> 8) & 0xFF) / 255f,
            (rgb & 0xFF) / 255f);
    }

    static RectTransform NewRect(string name, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = pivot;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        return rt;
    }

    static RectTransform StretchRect(string name, Transform parent)
    {
        var rt = NewRect(name, parent, Vector2.zero, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        rt.anchorMax = Vector2.one;
        return rt;
    }

    Image MakeImage(RectTransform rt, Color color, bool sliced = true)
    {
        var img = rt.gameObject.AddComponent<Image>();
        img.color = color;
        img.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
        img.raycastTarget = false;
        return img;
    }

    Text MakeText(RectTransform rt, string text, int size, Color color, TextAnchor align,
        FontStyle style = FontStyle.Normal, Font font = null)
    {
        if (font == null)
        {
            font = uiFont;
            if (font == null) font = FallbackFont();
        }
        var t = rt.gameObject.AddComponent<Text>();
        t.font = font;
        t.text = text;
        t.fontSize = size;
        t.color = color;
        t.alignment = align;
        t.fontStyle = style;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        return t;
    }

    static Font FallbackFont()
    {
        Font f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (f == null) f = Resources.GetBuiltinResource<Font>("Arial.ttf");
        return f;
    }

    static Outline AddOutline(RectTransform rt, Color color, Vector2 distance)
    {
        var o = rt.gameObject.AddComponent<Outline>();
        o.effectColor = color;
        o.effectDistance = distance;
        o.useGraphicAlpha = true;
        return o;
    }
}
