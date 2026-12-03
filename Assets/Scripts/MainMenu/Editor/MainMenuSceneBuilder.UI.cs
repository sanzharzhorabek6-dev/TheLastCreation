using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public static partial class MainMenuSceneBuilder
{
    static readonly Color Gold = new Color(0.91f, 0.82f, 0.56f);
    static readonly Color Muted = new Color(0.6f, 0.6f, 0.68f);
    static Font uiFont;

    static void BuildUI()
    {
        uiFont = LoadUiFont();

        var canvasGo = new GameObject("MainMenuCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

        var ctrl = canvasGo.AddComponent<MainMenuUIController>();
        Transform canvasT = canvasGo.transform;

        // Градиентное затемнение слева (спрайт назначает контроллер)
        var backdrop = StretchRect("Backdrop", canvasT);
        var backdropImg = MakeImage(backdrop, new Color(0.02f, 0.02f, 0.035f, 1f), false);
        backdropImg.raycastTarget = false;
        ctrl.backdropGradient = backdropImg;

        // Главная панель слева
        var panel = NewRect("MenuPanel", canvasT, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(90f, 0f), new Vector2(620f, 720f));
        MakeImage(panel, new Color(0.03f, 0.03f, 0.05f, 0.8f));
        AddOutline(panel, new Color(Gold.r, Gold.g, Gold.b, 0.35f), new Vector2(2f, -2f));
        ctrl.menuGroup = panel.gameObject.AddComponent<CanvasGroup>();

        var titleRt = NewRect("Title", panel, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(580f, 170f));
        var title = MakeText(titleRt, "SHADOWS\nOF THE CRYPT", 66, Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
        ctrl.titleGlow = AddOutline(titleRt, new Color(0.3f, 0.85f, 1f, 0.3f), new Vector2(3f, -3f));

        MakeText(NewRect("Subtitle", panel, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -222f), new Vector2(580f, 30f)),
            "ДРЕВНИЙ ЗАЛ · ГЛАВА I", 20, new Color(0.6f, 0.78f, 0.82f), TextAnchor.MiddleCenter);

        MakeImage(NewRect("LineLeft", panel, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-135f, -262f), new Vector2(220f, 2f)),
            new Color(Gold.r, Gold.g, Gold.b, 0.7f), false);
        MakeImage(NewRect("LineRight", panel, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(135f, -262f), new Vector2(220f, 2f)),
            new Color(Gold.r, Gold.g, Gold.b, 0.7f), false);
        var diamond = MakeImage(NewRect("Diamond", panel, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -262f), new Vector2(12f, 12f)),
            Gold, false);
        diamond.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);

        string[] labels = { "ИГРАТЬ", "ВЫБОР УРОВНЯ", "НАСТРОЙКИ", "ВЫХОД" };
        ctrl.mainButtons = new MenuButton[labels.Length];
        for (int i = 0; i < labels.Length; i++)
        {
            ctrl.mainButtons[i] = MakeMenuButton(panel, "MenuButton_" + labels[i], labels[i],
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -330f - i * 86f),
                new Vector2(480f, 68f), 26, TextAnchor.MiddleLeft, 16f);
        }

        MakeText(NewRect("Footer", panel, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 24f), new Vector2(580f, 26f)),
            "Процедурная диорама · Unity MVP", 16, Muted, TextAnchor.MiddleCenter);

        // Уведомления
        var notif = NewRect("Notification", canvasT, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 60f), new Vector2(760f, 64f));
        MakeImage(notif, new Color(0.03f, 0.03f, 0.05f, 0.92f));
        AddOutline(notif, new Color(Gold.r, Gold.g, Gold.b, 0.45f), new Vector2(2f, -2f));
        ctrl.notificationGroup = notif.gameObject.AddComponent<CanvasGroup>();
        ctrl.notificationGroup.alpha = 0f;
        ctrl.notificationText = MakeText(StretchRect("Text", notif), "", 24, Gold, TextAnchor.MiddleCenter);

        BuildLevelModal(ctrl, canvasT);
        BuildSettingsModal(ctrl, canvasT);

        ctrl.menuGroup.alpha = 0f;
    }

    static void BuildLevelModal(MainMenuUIController ctrl, Transform canvasT)
    {
        var root = StretchRect("LevelSelectModal", canvasT);
        MakeImage(root, new Color(0f, 0f, 0f, 0.72f), false);
        ctrl.levelModal = root.gameObject.AddComponent<CanvasGroup>();

        var panel = NewRect("Panel", root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1500f, 760f));
        MakeImage(panel, new Color(0.035f, 0.035f, 0.05f, 0.97f));
        AddOutline(panel, new Color(Gold.r, Gold.g, Gold.b, 0.35f), new Vector2(2f, -2f));

        MakeText(NewRect("Title", panel, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -50f), new Vector2(1000f, 60f)),
            "ВЫБОР УРОВНЯ", 44, Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
        MakeText(NewRect("Subtitle", panel, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -102f), new Vector2(1000f, 30f)),
            "Пройдите уровень, чтобы открыть следующий", 20, Muted, TextAnchor.MiddleCenter);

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
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 40f), new Vector2(360f, 60f), 24, TextAnchor.MiddleCenter, 12f);

        root.gameObject.SetActive(false);
    }

    static void BuildSettingsModal(MainMenuUIController ctrl, Transform canvasT)
    {
        var root = StretchRect("SettingsModal", canvasT);
        MakeImage(root, new Color(0f, 0f, 0f, 0.72f), false);
        ctrl.settingsModal = root.gameObject.AddComponent<CanvasGroup>();

        var panel = NewRect("Panel", root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(900f, 620f));
        MakeImage(panel, new Color(0.035f, 0.035f, 0.05f, 0.97f));
        AddOutline(panel, new Color(Gold.r, Gold.g, Gold.b, 0.35f), new Vector2(2f, -2f));

        MakeText(NewRect("Title", panel, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -50f), new Vector2(600f, 60f)),
            "НАСТРОЙКИ", 44, Gold, TextAnchor.MiddleCenter, FontStyle.Bold);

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
                new Vector2(150f, 54f), 20, TextAnchor.MiddleCenter, 0f);
        }

        ctrl.settingsCloseButton = MakeMenuButton(panel, "SettingsCloseButton", "НАЗАД",
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 40f), new Vector2(300f, 60f), 24, TextAnchor.MiddleCenter, 12f);

        root.gameObject.SetActive(false);
    }

    static string LevelTitle(int index)
    {
        string[] titles = { "Склеп Забвения", "Залы Пепла", "Корни Бездны", "Сердце Хранителя" };
        return titles[index];
    }

    static void MakeSettingLabel(Transform panel, string text, float y)
    {
        MakeText(NewRect("Label", panel, new Vector2(0.5f, 1f), new Vector2(0f, 0.5f), new Vector2(-400f, y), new Vector2(280f, 30f)),
            text, 22, new Color(0.8f, 0.76f, 0.68f), TextAnchor.MiddleLeft);
    }

    static Text MakeValueText(Transform panel, string name, float y)
    {
        return MakeText(NewRect(name, panel, new Vector2(0.5f, 1f), new Vector2(0f, 0.5f), new Vector2(330f, y), new Vector2(110f, 30f)),
            "", 22, Gold, TextAnchor.MiddleLeft);
    }

    static Slider MakeSlider(Transform panel, string name, float y, float min, float max)
    {
        var root = NewRect(name, panel, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(100f, y), new Vector2(340f, 22f));
        var slider = root.gameObject.AddComponent<Slider>();
        slider.minValue = min;
        slider.maxValue = max;
        slider.direction = Slider.Direction.LeftToRight;

        var track = NewRect("Background", root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(340f, 8f));
        MakeImage(track, new Color(0.14f, 0.13f, 0.17f, 1f));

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
        var handle = NewRect("Handle", handleArea, new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(22f, 22f));
        var handleImg = MakeImage(handle, new Color(1f, 0.9f, 0.65f), false);

        slider.fillRect = fill;
        slider.handleRect = handle;
        slider.targetGraphic = handleImg;
        return slider;
    }

    static MenuButton MakeLevelCard(Transform parent, int index, string title, Vector2 pos, Vector2 size,
        out Text status, out Image lockIcon)
    {
        var card = MakeMenuButton(parent, "LevelCard" + (index + 1), "", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), pos, size,
            28, TextAnchor.MiddleCenter, 10f);
        SetRect(card.label.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 40f), new Vector2(size.x - 40f, 130f));
        card.label.text = title;
        card.label.alignment = TextAnchor.MiddleCenter;

        RectTransform visual = card.visual;
        MakeText(NewRect("Number", visual, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -34f), new Vector2(size.x - 40f, 30f)),
            "УРОВЕНЬ " + (index + 1), 20, Muted, TextAnchor.MiddleCenter);
        lockIcon = MakeImage(NewRect("LockIcon", visual, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -70f), new Vector2(90f, 90f)),
            new Color(0.6f, 0.58f, 0.62f, 0.95f), false);
        lockIcon.preserveAspect = true;
        status = MakeText(NewRect("Status", visual, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 30f), new Vector2(size.x - 40f, 30f)),
            "ЗАКРЫТО", 20, Muted, TextAnchor.MiddleCenter);
        return card;
    }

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
        var bg = MakeImage(visual, new Color(0.07f, 0.06f, 0.09f, 0.85f));
        var accentRt = NewRect("Accent", visual, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(4f, size.y * 0.6f));
        var accent = MakeImage(accentRt, Gold, false);

        var labelRt = StretchRect("Label", visual);
        labelRt.offsetMin = align == TextAnchor.MiddleLeft ? new Vector2(26f, 0f) : new Vector2(10f, 0f);
        labelRt.offsetMax = new Vector2(-16f, 0f);
        var label = MakeText(labelRt, text, fontSize, new Color(0.78f, 0.74f, 0.66f), align, FontStyle.Bold);

        var mb = root.gameObject.AddComponent<MenuButton>();
        mb.visual = visual;
        mb.background = bg;
        mb.accent = accent;
        mb.label = label;
        mb.group = group;
        mb.hoverShift = hoverShift;
        return mb;
    }

    static Font LoadUiFont()
    {
        Font font = null;
        try { font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); } catch (System.Exception) { }
        if (font == null)
        {
            try { font = Resources.GetBuiltinResource<Font>("Arial.ttf"); } catch (System.Exception) { }
        }
        return font;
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

    static Text MakeText(RectTransform rt, string text, int size, Color color, TextAnchor align, FontStyle style = FontStyle.Normal)
    {
        var t = rt.gameObject.AddComponent<Text>();
        t.font = uiFont;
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
