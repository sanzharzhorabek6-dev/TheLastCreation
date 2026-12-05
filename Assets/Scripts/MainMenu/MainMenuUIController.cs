using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
#if UNITY_EDITOR
using UnityEditor;
#endif

public static class MainMenuSettings
{
    public const string VolumeKey = "Settings.Volume";
    public const string SensitivityKey = "Settings.MouseSensitivity";
    public const string QualityKey = "Settings.Quality";
    public const string UnlockedLevelKey = "Progress.UnlockedLevel";

    public static float Volume => PlayerPrefs.GetFloat(VolumeKey, 0.7f);
    public static float MouseSensitivity => PlayerPrefs.GetFloat(SensitivityKey, 1f);
    // 0 = Low, 1 = Medium, 2 = High
    public static int Quality => PlayerPrefs.GetInt(QualityKey, 1);
    public static int UnlockedLevel => PlayerPrefs.GetInt(UnlockedLevelKey, 1);
}

public sealed class MainMenuUIController : MonoBehaviour
{
    static readonly string[] LevelTitles = { "Склеп Забвения", "Залы Пепла", "Корни Бездны", "Сердце Хранителя" };

    [Header("Main Menu")]
    public CanvasGroup menuGroup;
    public MenuButton[] mainButtons = new MenuButton[4];
    public Image backdropGradient;
    public Outline titleGlow;
    public CanvasGroup notificationGroup;
    public Text notificationText;

    [Header("Level Select")]
    public CanvasGroup levelModal;
    public MenuButton[] levelCards = new MenuButton[4];
    public Text[] levelStatusTexts = new Text[4];
    public Image[] levelLockIcons = new Image[4];
    public MenuButton levelCloseButton;

    [Header("Settings")]
    public CanvasGroup settingsModal;
    public Slider volumeSlider;
    public Text volumeValue;
    public Slider sensitivitySlider;
    public Text sensitivityValue;
    public MenuButton[] qualityButtons = new MenuButton[3];
    public MenuButton settingsCloseButton;

    [Header("Scenes")]
    public string levelSceneFormat = "Level_{0}";
    public float loadDelay = 1.6f;

    CanvasGroup activeModal;
    Coroutine notifyRoutine;

    void Awake()
    {
        ApplyArt();
    }

    void OnEnable()
    {
        // Гарантируем, что курсор свободен и виден в главном меню,
        // даже если игровая сцена заблокировала его перед выходом.
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    void Start()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        WireButtons();
        ApplySettings();
        RefreshLevelCards();
        StartCoroutine(FadeGroup(menuGroup, 0f, 1f, 0.8f));
        for (int i = 0; i < mainButtons.Length; i++)
        {
            StartCoroutine(mainButtons[i].PlayIntro(0.25f + i * 0.12f));
        }
    }

    void Update()
    {
        if (titleGlow != null)
        {
            Color c = titleGlow.effectColor;
            c.a = 0.22f + 0.18f * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 1.4f));
            titleGlow.effectColor = c;
        }
        if (activeModal != null && Input.GetKeyDown(KeyCode.Escape))
        {
            CloseModal();
        }
    }

    void ApplyArt()
    {
        foreach (Image image in GetComponentsInChildren<Image>(true))
        {
            if (image.sprite == null) image.sprite = ProceduralUIArt.Rounded;
        }
        if (backdropGradient != null) backdropGradient.sprite = ProceduralUIArt.Fade;
        foreach (Image icon in levelLockIcons)
        {
            if (icon != null) icon.sprite = ProceduralUIArt.Lock;
        }
    }

    void WireButtons()
    {
        mainButtons[0].Clickable.onClick.AddListener(OnPlay);
        mainButtons[1].Clickable.onClick.AddListener(OnLevelSelect);
        mainButtons[2].Clickable.onClick.AddListener(() => OpenModal(settingsModal));
        mainButtons[3].Clickable.onClick.AddListener(OnQuit);

        for (int i = 0; i < levelCards.Length; i++)
        {
            int index = i;
            levelCards[i].Clickable.onClick.AddListener(() => OnLevelCard(index));
        }
        levelCloseButton.Clickable.onClick.AddListener(CloseModal);
        settingsCloseButton.Clickable.onClick.AddListener(CloseModal);

        volumeSlider.onValueChanged.AddListener(OnVolumeChanged);
        sensitivitySlider.onValueChanged.AddListener(OnSensitivityChanged);
        for (int i = 0; i < qualityButtons.Length; i++)
        {
            int quality = i;
            qualityButtons[i].Clickable.onClick.AddListener(() => OnQualityChanged(quality));
        }
    }

    void OnPlay()
    {
        StartLevel(1);
    }

    void OnLevelSelect()
    {
        RefreshLevelCards();
        OpenModal(levelModal);
    }

    void OnLevelCard(int index)
    {
        int level = index + 1;
        if (level > MainMenuSettings.UnlockedLevel)
        {
            ShowNotification($"Уровень {level} закрыт. Пройдите предыдущие уровни.");
            return;
        }
        CloseModal();
        StartLevel(level);
    }

    void StartLevel(int level)
    {
        ShowNotification($"Загрузка Уровня {level}...");
        StartCoroutine(LoadLevelRoutine(level));
    }

    IEnumerator LoadLevelRoutine(int level)
    {
        yield return new WaitForSecondsRealtime(loadDelay);
        string sceneName = string.Format(levelSceneFormat, level);
        if (Application.CanStreamedLevelBeLoaded(sceneName))
        {
            SceneManager.LoadScene(sceneName);
        }
        else
        {
            Debug.Log($"[MainMenu] Сцена '{sceneName}' ещё не добавлена в Build Settings. Переход пропущен.");
        }
    }

    void OnQuit()
    {
        Application.Quit();
#if UNITY_EDITOR
        EditorApplication.isPlaying = false;
#endif
    }

    void RefreshLevelCards()
    {
        int unlocked = MainMenuSettings.UnlockedLevel;
        for (int i = 0; i < levelCards.Length; i++)
        {
            bool open = i + 1 <= unlocked;
            if (levelStatusTexts[i] != null)
            {
                levelStatusTexts[i].text = open ? "ОТКРЫТО" : "ЗАКРЫТО";
                // Пергаментное золото для открытых, приглушённый багрянец для закрытых.
                levelStatusTexts[i].color = open ? new Color(0.92f, 0.88f, 0.68f) : new Color(0.70f, 0.31f, 0.31f);
            }
            if (levelLockIcons[i] != null) levelLockIcons[i].enabled = !open;
        }
    }

    void ApplySettings()
    {
        volumeSlider.SetValueWithoutNotify(MainMenuSettings.Volume);
        sensitivitySlider.SetValueWithoutNotify(MainMenuSettings.MouseSensitivity);
        ApplyVolume(MainMenuSettings.Volume);
        ApplySensitivityLabel(MainMenuSettings.MouseSensitivity);
        ApplyQuality(MainMenuSettings.Quality);
    }

    void OnVolumeChanged(float value)
    {
        PlayerPrefs.SetFloat(MainMenuSettings.VolumeKey, value);
        ApplyVolume(value);
    }

    void ApplyVolume(float value)
    {
        AudioListener.volume = value;
        if (volumeValue != null) volumeValue.text = Mathf.RoundToInt(value * 100f) + "%";
    }

    void OnSensitivityChanged(float value)
    {
        PlayerPrefs.SetFloat(MainMenuSettings.SensitivityKey, value);
        ApplySensitivityLabel(value);
    }

    void ApplySensitivityLabel(float value)
    {
        if (sensitivityValue != null) sensitivityValue.text = value.ToString("0.0");
    }

    void OnQualityChanged(int quality)
    {
        PlayerPrefs.SetInt(MainMenuSettings.QualityKey, quality);
        ApplyQuality(quality);
    }

    void ApplyQuality(int quality)
    {
        QualitySettings.SetQualityLevel(QualityIndex(quality), false);
        for (int i = 0; i < qualityButtons.Length; i++)
        {
            qualityButtons[i].selected = i == quality;
        }
    }

    static int QualityIndex(int quality)
    {
        string[] names = QualitySettings.names;
        string wanted = quality == 0 ? "Low" : quality == 1 ? "Medium" : "High";
        int index = System.Array.IndexOf(names, wanted);
        if (index >= 0) return index;
        return Mathf.Clamp(Mathf.RoundToInt(quality * 0.5f * (names.Length - 1)), 0, names.Length - 1);
    }

    void OpenModal(CanvasGroup modal)
    {
        if (activeModal != null || modal == null) return;
        activeModal = modal;
        modal.alpha = 0f;
        modal.gameObject.SetActive(true);
        StartCoroutine(FadeGroup(modal, 0f, 1f, 0.22f));
    }

    void CloseModal()
    {
        if (activeModal == null) return;
        PlayerPrefs.Save();
        StartCoroutine(CloseRoutine(activeModal));
        activeModal = null;
    }

    IEnumerator CloseRoutine(CanvasGroup modal)
    {
        yield return FadeGroup(modal, modal.alpha, 0f, 0.18f);
        modal.gameObject.SetActive(false);
    }

    void ShowNotification(string message)
    {
        notificationText.text = message;
        if (notifyRoutine != null) StopCoroutine(notifyRoutine);
        notifyRoutine = StartCoroutine(NotificationRoutine());
    }

    IEnumerator NotificationRoutine()
    {
        yield return FadeGroup(notificationGroup, notificationGroup.alpha, 1f, 0.2f);
        yield return new WaitForSecondsRealtime(2.4f);
        yield return FadeGroup(notificationGroup, 1f, 0f, 0.5f);
    }

    static IEnumerator FadeGroup(CanvasGroup group, float from, float to, float duration)
    {
        if (group == null) yield break;
        float t = 0f;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            group.alpha = Mathf.Lerp(from, to, t / duration);
            yield return null;
        }
        group.alpha = to;
    }
}

// Процедурные спрайты для UI: скруглённый прямоугольник, горизонтальное затемнение, иконка замка.
public static class ProceduralUIArt
{
    static Sprite rounded;
    static Sprite fade;
    static Sprite lockIcon;

    public static Sprite Rounded
    {
        get
        {
            if (rounded == null) rounded = MakeRounded(64, 14);
            return rounded;
        }
    }

    public static Sprite Fade
    {
        get
        {
            if (fade == null) fade = MakeFade(256);
            return fade;
        }
    }

    public static Sprite Lock
    {
        get
        {
            if (lockIcon == null) lockIcon = MakeLock(64);
            return lockIcon;
        }
    }

    static Texture2D NewTexture(int w, int h)
    {
        return new Texture2D(w, h, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };
    }

    static Sprite MakeRounded(int size, int radius)
    {
        var tex = NewTexture(size, size);
        var pixels = new Color32[size * size];
        float half = size * 0.5f;
        float inner = half - radius;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = Mathf.Max(Mathf.Abs(x + 0.5f - half) - inner, 0f);
                float dy = Mathf.Max(Mathf.Abs(y + 0.5f - half) - inner, 0f);
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Clamp01(radius - d + 0.5f);
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
            }
        }
        tex.SetPixels32(pixels);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0,
            SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
    }

    static Sprite MakeFade(int width)
    {
        var tex = NewTexture(width, 4);
        var pixels = new Color32[width * 4];
        for (int x = 0; x < width; x++)
        {
            float k = x / (float)(width - 1);
            float a = Mathf.Pow(1f - k, 1.6f) * 0.95f;
            for (int y = 0; y < 4; y++) pixels[y * width + x] = new Color32(255, 255, 255, (byte)(a * 255f));
        }
        tex.SetPixels32(pixels);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, width, 4), new Vector2(0.5f, 0.5f), 100f);
    }

    static Sprite MakeLock(int size)
    {
        var tex = NewTexture(size, size);
        var pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float px = x + 0.5f;
                float py = y + 0.5f;
                bool body = px >= 14f && px <= 50f && py >= 4f && py <= 30f;
                float d = Vector2.Distance(new Vector2(px, py), new Vector2(32f, 34f));
                bool shackle = (py >= 34f && d >= 10f && d <= 15f)
                            || (py < 34f && py >= 26f && ((px >= 17f && px <= 22f) || (px >= 42f && px <= 47f)));
                bool keyhole = Vector2.Distance(new Vector2(px, py), new Vector2(32f, 18f)) < 3.2f;
                bool on = (body || shackle) && !keyhole;
                pixels[y * size + x] = on ? new Color32(255, 255, 255, 255) : new Color32(0, 0, 0, 0);
            }
        }
        tex.SetPixels32(pixels);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }
}
