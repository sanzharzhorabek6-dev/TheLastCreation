using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// UI главного меню в стиле Dark Fantasy (Dark Souls / Blasphemous / The Witcher).
// Текстуры генерируются Assets/Editor/GenerateDarkFantasyUI.cs,
// шрифты проекта: Cinzel Decorative (заголовок) и Cormorant Garamond (текст, кириллица).
public static partial class MainMenuSceneBuilder
{
    // Палитра: угольно-чёрный, состаренное золото/бронза, пергамент, приглушённый багрянец.
    static readonly Color Charcoal = HexColor(0x0D0C0E);
    static readonly Color Gold = HexColor(0xC8A25C);
    static readonly Color GoldBright = HexColor(0xE5C585);
    static readonly Color Parchment = HexColor(0xEAE2D3);
    static readonly Color Crimson = HexColor(0x6E262B);
    static readonly Color ParchmentDim = new Color(0.68f, 0.64f, 0.56f, 0.9f);

    static Font titleFont; // Cinzel Decorative Black — заголовок игры.
    static Font uiFont;    // Cormorant Garamond SemiBold — кнопки и подписи (кириллица).

    static Sprite frameSprite;    // ButtonFrame.png — обсидиановая плашка с бронзовой рамкой.
    static Sprite glowSprite;     // ButtonHoverGlow.png — янтарное свечение при наведении.
    static Sprite dividerSprite;  // DividerOrnament.png — орнамент-разделитель с ромбом.

    public static void BuildUI()
    {
        LoadArt();

        // Пересборка UI не должна плодить дубликаты канваса.
        GameObject old = GameObject.Find("MainMenuCanvas");
        if (old != null) Object.DestroyImmediate(old);

        var canvasGo = new GameObject("MainMenuCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        if (Object.FindObjectOfType<EventSystem>() == null)
        {
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        }

        var ctrl = canvasGo.AddComponent<MainMenuUIController>();
        Transform canvasT = canvasGo.transform;

        // Тёмная виньетка-затемнение слева для читаемости (спрайт Fade назначает контроллер).
        // Правая часть экрана остаётся открытой — 3D-фон хорошо виден.
        var backdrop = StretchRect("Backdrop", canvasT);
        var backdropImg = MakeImage(backdrop, new Color(Charcoal.r, Charcoal.g, Charcoal.b, 0.97f), false);
        backdropImg.raycastTarget = false;
        ctrl.backdropGradient = backdropImg;

        // Главная панель в левой трети экрана: обсидиановая плита с бронзовой рамкой.
        var panel = NewRect("MenuPanel", canvasT, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
            new Vector2(80f, 0f), new Vector2(600f, 700f));
        var panelImg = MakeImage(panel, new Color(1f, 1f, 1f, 0.97f));
        panelImg.sprite = frameSprite;
        AddOutline(panel, new Color(Gold.r, Gold.g, Gold.b, 0.22f), new Vector2(2f, -2f));
        ctrl.menuGroup = panel.gameObject.AddComponent<CanvasGroup>();

        // Заголовок игры: Cinzel Decorative, светлое золото, тёплое пульсирующее сияние.
        var titleRt = NewRect("Title", panel, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0f, -40f), new Vector2(560f, 150f));
        MakeText(titleRt, "SHADOWS\nOF THE CRYPT", 60, GoldBright, TextAnchor.MiddleCenter,
            FontStyle.Bold, titleFont);
        ctrl.titleGlow = AddOutline(titleRt, new Color(GoldBright.r, GoldBright.g, GoldBright.b, 0.32f),
            new Vector2(4f, -4f));

        MakeText(NewRect("Subtitle", panel, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -212f), new Vector2(560f, 30f)),
            "ДРЕВНИЙ ЗАЛ · ГЛАВА I", 21, ParchmentDim, TextAnchor.MiddleCenter, FontStyle.Italic);

        // Орнамент-разделитель с ромбом: отделяет заголовок от кнопок.
        var divider = MakeImage(NewRect("Divider", panel, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0f, -254f), new Vector2(512f, 48f)), new Color(1f, 1f, 1f, 0.95f));
        if (dividerSprite != null) divider.sprite = dividerSprite;

        string[] labels = { "ИГРАТЬ", "ВЫБОР УРОВНЯ", "НАСТРОЙКИ", "ВЫХОД" };
        ctrl.mainButtons = new MenuButton[labels.Length];
        for (int i = 0; i < labels.Length; i++)
        {
            ctrl.mainButtons[i] = MakeMenuButton(panel, "MenuButton_" + labels[i], labels[i],
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -310f - i * 84f),
                new Vector2(480f, 64f), 26, TextAnchor.MiddleLeft, 7f);
        }

        MakeText(NewRect("Footer", panel, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 24f), new Vector2(560f, 26f)),
            "Процедурная диорама · Unity MVP", 16, ParchmentDim, TextAnchor.MiddleCenter, FontStyle.Italic);

        // Уведомления
        var notif = NewRect("Notification", canvasT, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
            new Vector2(0f, 60f), new Vector2(760f, 64f));
        var notifImg = MakeImage(notif, new Color(1f, 1f, 1f, 0.97f));
        notifImg.sprite = frameSprite;
        AddOutline(notif, new Color(Gold.r, Gold.g, Gold.b, 0.4f), new Vector2(2f, -2f));
        ctrl.notificationGroup = notif.gameObject.AddComponent<CanvasGroup>();
        ctrl.notificationGroup.alpha = 0f;
        ctrl.notificationText = MakeText(StretchRect("Text", notif), "", 22, Parchment, TextAnchor.MiddleCenter);

        BuildLevelModal(ctrl, canvasT);
        BuildSettingsModal(ctrl, canvasT);

        ctrl.menuGroup.alpha = 0f;
    }

    static void BuildLevelModal(MainMenuUIController ctrl, Transform canvasT)
    {
        var root = StretchRect("LevelSelectModal", canvasT);
        MakeImage(root, new Color(0.02f, 0.018f, 0.03f, 0.78f), false);
        ctrl.levelModal = root.gameObject.AddComponent<CanvasGroup>();

        var panel = NewRect("Panel", root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            Vector2.zero, new Vector2(1500f, 760f));
        var panelImg = MakeImage(panel, new Color(1f, 1f, 1f, 0.98f));
        panelImg.sprite = frameSprite;
        AddOutline(panel, new Color(Gold.r, Gold.g, Gold.b, 0.25f), new Vector2(2f, -2f));

        MakeText(NewRect("Title", panel, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -50f), new Vector2(1000f, 60f)),
            "ВЫБОР УРОВНЯ", 40, GoldBright, TextAnchor.MiddleCenter, FontStyle.Bold);
        MakeText(NewRect("Subtitle", panel, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -104f), new Vector2(1000f, 30f)),
            "Пройдите уровень, чтобы открыть следующий", 20, ParchmentDim, TextAnchor.MiddleCenter, FontStyle.Italic);

        var cards = new MenuButton[4];
        var statuses = new Text[4];
        var locks = new Image[4];
        Vector2 cardSize = new Vector2(330f, 460f);
        for (int i = 0; i < 4; i++)
        {
            float x = -555f + i * 370f;
            cards[i] = MakeLevelCard(panel, i, LevelTitle(i), new Vector2(x, -170f), cardSize, out statuses[i], out locks[i]);
        }
        ctrl.levelCards = cards;
        ctrl.levelStatusTexts = statuses;
        ctrl.levelLockIcons = locks;

        ctrl.levelCloseButton = MakeMenuButton(panel, "LevelCloseButton", "ЗАКРЫТЬ",
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 40f),
            new Vector2(340f, 60f), 24, TextAnchor.MiddleCenter, 6f);

        root.gameObject.SetActive(false);
    }

    static void BuildSettingsModal(MainMenuUIController ctrl, Transform canvasT)
    {
        var root = StretchRect("SettingsModal", canvasT);
        MakeImage(root, new Color(0.02f, 0.018f, 0.03f, 0.78f), false);
        ctrl.settingsModal = root.gameObject.AddComponent<CanvasGroup>();

        var panel = NewRect("Panel", root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            Vector2.zero, new Vector2(900f, 620f));
        var panelImg = MakeImage(panel, new Color(1f, 1f, 1f, 0.98f));
        panelImg.sprite = frameSprite;
        AddOutline(panel, new Color(Gold.r, Gold.g, Gold.b, 0.25f), new Vector2(2f, -2f));

        MakeText(NewRect("Title", panel, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -50f), new Vector2(600f, 60f)),
            "НАСТРОЙКИ", 40, GoldBright, TextAnchor.MiddleCenter, FontStyle.Bold);

        MakeSettingLabel(panel, "Громкость звука", -170f);
        ctrl.volumeSlider = MakeSlider(panel, "VolumeSlider", -170f, 0f, 1f);
        ctrl.volumeValue = MakeValueText(panel, "VolumeValue", -170f);

        MakeSettingLabel(panel, "Чувствительность мыши", -270f);
        ctrl.sensitivitySlider = MakeSlider(panel, "SensitivitySlider", -270f, 0.2f, 3f);
        ctrl.sensitivityValue = MakeValueText(panel, "SensitivityValue", -270f);

        MakeSettingLabel(panel, "Качество графики", -380f);
        string[] qualityLabels = { "LOW", "MEDIUM", "HIGH" };
        float[] qualityX = { -40f, 130f, 300f };
        ctrl.qualityButtons = new MenuButton[3];
        for (int i = 0; i < 3; i++)
        {
            ctrl.qualityButtons[i] = MakeMenuButton(panel, "Quality_" + qualityLabels[i], qualityLabels[i],
                new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(qualityX[i], -380f),
                new Vector2(150f, 54f), 18, TextAnchor.MiddleCenter, 0f);
        }

        ctrl.settingsCloseButton = MakeMenuButton(panel, "SettingsCloseButton", "НАЗАД",
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 40f),
            new Vector2(300f, 60f), 24, TextAnchor.MiddleCenter, 6f);

        root.gameObject.SetActive(false);
    }

    static string LevelTitle(int index)
    {
        string[] titles = { "Склеп Забвения", "Залы Пепла", "Корни Бездны", "Сердце Хранителя" };
        return titles[index];
    }

    static void MakeSettingLabel(Transform panel, string text, float y)
    {
        MakeText(NewRect("Label", panel, new Vector2(0.5f, 1f), new Vector2(0f, 0.5f),
                new Vector2(-400f, y), new Vector2(280f, 30f)),
            text, 22, Parchment, TextAnchor.MiddleLeft);
    }

    static Text MakeValueText(Transform panel, string name, float y)
    {
        return MakeText(NewRect(name, panel, new Vector2(0.5f, 1f), new Vector2(0f, 0.5f),
                new Vector2(330f, y), new Vector2(110f, 30f)),
            "", 22, GoldBright, TextAnchor.MiddleLeft);
    }

    static Slider MakeSlider(Transform panel, string name, float y, float min, float max)
    {
        var root = NewRect(name, panel, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f),
            new Vector2(100f, y), new Vector2(340f, 22f));
        var slider = root.gameObject.AddComponent<Slider>();
        slider.minValue = min;
        slider.maxValue = max;
        slider.direction = Slider.Direction.LeftToRight;

        var track = NewRect("Background", root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            Vector2.zero, new Vector2(340f, 8f));
        MakeImage(track, new Color(0.115f, 0.106f, 0.125f, 1f));

        var fillArea = StretchRect("Fill Area", root);
        fillArea.offsetMin = new Vector2(5f, 0f);
        fillArea.offsetMax = new Vector2(-5f, 0f);
        var fill = StretchRect("Fill", fillArea);
        fill.offsetMin = Vector2.zero;
        fill.offsetMax = Vector2.zero;
        MakeImage(fill, Gold);

        var handleArea = StretchRect("Handle Slide Area", root);
        handleArea.offsetMin = new Vector2(10f, 0f);
        handleArea.offsetMax = new Vector2(-10f, 0f);
        var handle = NewRect("Handle", handleArea, new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f),
            Vector2.zero, new Vector2(22f, 22f));
        var handleImg = MakeImage(handle, Parchment, false);

        slider.fillRect = fill;
        slider.handleRect = handle;
        slider.targetGraphic = handleImg;
        return slider;
    }

    static MenuButton MakeLevelCard(Transform parent, int index, string title, Vector2 pos, Vector2 size,
        out Text status, out Image lockIcon)
    {
        var card = MakeMenuButton(parent, "LevelCard" + (index + 1), "", new Vector2(0.5f, 1f),
            new Vector2(0.5f, 1f), pos, size, 28, TextAnchor.MiddleCenter, 6f);
        SetRect(card.label.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0f, 40f), new Vector2(size.x - 40f, 130f));
        card.label.text = title;
        card.label.alignment = TextAnchor.MiddleCenter;

        RectTransform visual = card.visual;
        MakeText(NewRect("Number", visual, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -34f), new Vector2(size.x - 40f, 30f)),
            "УРОВЕНЬ " + (index + 1), 18, ParchmentDim, TextAnchor.MiddleCenter);
        lockIcon = MakeImage(NewRect("LockIcon", visual, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -70f), new Vector2(90f, 90f)),
            new Color(0.62f, 0.58f, 0.52f, 0.95f), false);
        lockIcon.preserveAspect = true;
        status = MakeText(NewRect("Status", visual, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 30f), new Vector2(size.x - 40f, 30f)),
            "ЗАКРЫТО", 20, ParchmentDim, TextAnchor.MiddleCenter);
        return card;
    }

    // Кнопка меню: обсидиановая плашка ButtonFrame, янтарное свечение при наведении,
    // багровый вертикальный акцент и пергаментный текст, занимающийся золотом.
    static MenuButton MakeMenuButton(Transform parent, string name, string text, Vector2 anchor, Vector2 pivot,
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
        if (frameSprite != null) bg.sprite = frameSprite;

        // Мягкое янтарное свечение изнутри — проявляется при наведении.
        var glowRt = StretchRect("HoverGlow", visual);
        glowRt.offsetMin = new Vector2(10f, 6f);
        glowRt.offsetMax = new Vector2(-10f, -6f);
        var glow = MakeImage(glowRt, new Color(1f, 1f, 1f, 0f));
        if (glowSprite != null) glow.sprite = glowSprite;

        // Приглушённый тёмно-багровый акцент слева.
        var accentRt = NewRect("Accent", visual, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
            Vector2.zero, new Vector2(3f, size.y * 0.6f));
        var accent = MakeImage(accentRt, Crimson, false);

        var labelRt = StretchRect("Label", visual);
        labelRt.offsetMin = align == TextAnchor.MiddleLeft ? new Vector2(26f, 0f) : new Vector2(10f, 0f);
        labelRt.offsetMax = new Vector2(-16f, 0f);
        var label = MakeText(labelRt, text, fontSize, Parchment, align, FontStyle.Bold);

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
        mb.idleText = new Color(Parchment.r, Parchment.g, Parchment.b, 0.95f);
        mb.hoverText = GoldBright;
        mb.accentIdle = new Color(Crimson.r, Crimson.g, Crimson.b, 0.9f);
        mb.glowColor = GoldBright;
        mb.glowAlpha = 0.85f;
        return mb;
    }

    // Шрифты проекта: Cinzel Decorative — заголовок, Cormorant Garamond — кириллица.
    // Стандартные Arial/LiberationSans используются только как последний резерв.
    static void LoadArt()
    {
        titleFont = AssetDatabase.LoadAssetAtPath<Font>(
            "Assets/Fonts/Cinzel_Decorative,Cormorant_Garamond/Cinzel_Decorative/CinzelDecorative-Black.ttf");
        uiFont = AssetDatabase.LoadAssetAtPath<Font>(
            "Assets/Fonts/Cinzel_Decorative,Cormorant_Garamond/Cormorant_Garamond/static/CormorantGaramond-SemiBold.ttf");
        if (uiFont == null)
        {
            uiFont = AssetDatabase.LoadAssetAtPath<Font>(
                "Assets/Fonts/Cinzel_Decorative,Cormorant_Garamond/Cormorant_Garamond/static/CormorantGaramond-Bold.ttf");
        }
        if (uiFont == null)
        {
            try { uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); } catch (System.Exception) { }
        }
        if (titleFont == null) titleFont = uiFont;
        if (uiFont != null) Debug.Log("[MainMenuSceneBuilder] Шрифт UI: " + uiFont.name);
        if (titleFont != null) Debug.Log("[MainMenuSceneBuilder] Шрифт заголовка: " + titleFont.name);

        frameSprite = GenerateDarkFantasyUI.LoadSprite("ButtonFrame");
        if (frameSprite == null) frameSprite = ProceduralUIArt.Rounded;
        glowSprite = GenerateDarkFantasyUI.LoadSprite("ButtonHoverGlow");
        dividerSprite = GenerateDarkFantasyUI.LoadSprite("DividerOrnament");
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

    static void SetRect(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = pivot;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
    }

    static Image MakeImage(RectTransform rt, Color color, bool sliced = true)
    {
        var img = rt.gameObject.AddComponent<Image>();
        img.color = color;
        img.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
        return img;
    }

    static Text MakeText(RectTransform rt, string text, int size, Color color, TextAnchor align,
        FontStyle style = FontStyle.Normal, Font font = null)
    {
        var t = rt.gameObject.AddComponent<Text>();
        t.font = font != null ? font : uiFont;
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

    static Outline AddOutline(RectTransform rt, Color color, Vector2 distance)
    {
        var o = rt.gameObject.AddComponent<Outline>();
        o.effectColor = color;
        o.effectDistance = distance;
        o.useGraphicAlpha = true;
        return o;
    }
}
