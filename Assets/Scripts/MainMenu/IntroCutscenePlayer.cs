using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

/// <summary>
/// Кат-сцена перед главным меню: на старте сцены создаёт полноэкранный чёрный
/// оверлей поверх всего UI и проигрывает видео. По окончании (или по клику/клавише,
/// если skippable) оверлей плавно исчезает, открывая меню.
/// Повесьте на любой объект в сцене MainMenu — всё остальное скрипт создаёт сам.
/// </summary>
public sealed class IntroCutscenePlayer : MonoBehaviour
{
    [Header("Видео")]
    [Tooltip("Если пусто — загрузится Resources/Video/FirstCatScene")]
    public VideoClip introClip;

    [Header("Поведение")]
    public bool skippable = true;      // пропустить кликом/любой клавишей
    public bool playOnce = false;      // если true — только при первом запуске игры
    public float fadeOutTime = 0.8f;   // затухание оверлея в конце

    const string PlayedKey = "Intro.Played";
    const string DefaultClipPath = "Video/FirstCatScene";

    /// <summary>Идёт ли кат-сцена прямо сейчас (MenuMusicPlayer ждёт, пока false).</summary>
    public static bool IntroActive { get; private set; }

    void Awake()
    {
        // Ставим флаг сразу в Awake, чтобы MenuMusicPlayer гарантированно увидел его
        // независимо от порядка выполнения скриптов. Если видео нет или оно уже
        // проигрывалось (playOnce) — корутина в первом же кадре сбросит флаг.
        IntroActive = true;
    }

    void OnDestroy()
    {
        if (IntroActive) IntroActive = false;
    }

    void Start()
    {
        StartCoroutine(PlayRoutine());
    }

    IEnumerator PlayRoutine()
    {
        VideoClip clip = introClip != null ? introClip : Resources.Load<VideoClip>(DefaultClipPath);
        if (clip == null)
        {
            Debug.LogWarning("[IntroCutscene] Видео не найдено (поле introClip пусто, Resources/Video/FirstCatScene отсутствует).");
            IntroActive = false;
            yield break;
        }
        if (playOnce && PlayerPrefs.GetInt(PlayedKey, 0) == 1)
        {
            IntroActive = false;
            yield break;
        }
        if (playOnce) PlayerPrefs.SetInt(PlayedKey, 1);

        // --- Оверлей: чёрный фон + видео, поверх всего UI, блокирует клики. ---
        GameObject canvasGo = new GameObject("IntroCutscene");
        Canvas canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000;
        canvasGo.AddComponent<GraphicRaycaster>();

        RectTransform canvasRt = canvasGo.GetComponent<RectTransform>();

        Image black = CreateStretched<Image>("Black", canvasRt);
        black.color = Color.black;

        RawImage videoImage = CreateStretched<RawImage>("Video", canvasRt);
        // Важно: цвет RawImage умножается на кадры видео. Должен быть белый,
        // иначе чёрный тинт делает ролик невидимым (чёрный экран).
        videoImage.color = Color.white;
        videoImage.raycastTarget = true;

        // Сохраняем пропорции видео (без растяжения на весь экран).
        var fitter = videoImage.gameObject.AddComponent<AspectRatioFitter>();
        fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        fitter.aspectRatio = clip.width / (float)clip.height;

        // --- RenderTexture по разрешению видео. ---
        RenderTexture rt = new RenderTexture((int)clip.width, (int)clip.height, 0, RenderTextureFormat.ARGB32);
        videoImage.texture = rt;

        VideoPlayer player = canvasGo.AddComponent<VideoPlayer>();
        player.clip = clip;
        player.renderMode = VideoRenderMode.RenderTexture;
        player.targetTexture = rt;
        player.audioOutputMode = VideoAudioOutputMode.Direct;
        player.playOnAwake = false;
        player.Prepare();

        float wait = 0f;
        while (!player.isPrepared && wait < 5f)
        {
            wait += Time.unscaledDeltaTime;
            yield return null;
        }
        if (!player.isPrepared)
        {
            Debug.LogWarning("[IntroCutscene] Видео не подготовилось за 5 сек — пропускаем кат-сцену.");
            IntroActive = false;
            rt.Release();
            Destroy(canvasGo);
            yield break;
        }

        player.frame = 0;
        player.Play();

        // --- Пока идёт видео: ждём конца или пропуска. ---
        while (player.isPlaying)
        {
            if (skippable && (Input.anyKeyDown || Input.GetMouseButtonDown(0))) break;
            yield return null;
        }

        player.Stop();

        // Кат-сцена завершена — музыка меню может начинаться (вместе с затуханием).
        IntroActive = false;

        // --- Плавное затухание в меню. ---
        float t = 0f;
        while (t < fadeOutTime)
        {
            t += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(t / fadeOutTime);
            black.color = new Color(0f, 0f, 0f, 1f - k);
            videoImage.color = new Color(1f, 1f, 1f, 1f - k);
            yield return null;
        }

        rt.Release();
        Object.Destroy(rt);
        Destroy(canvasGo);
    }

    static T CreateStretched<T>(string name, RectTransform parent) where T : Graphic
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        return go.AddComponent<T>();
    }
}
