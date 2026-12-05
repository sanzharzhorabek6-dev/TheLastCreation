using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Video;

/// <summary>
/// Финальная 2D мини-игра "Перегрузка артефакта".
/// Запускается из IncubatorRoarCutscene через BeginSequence():
/// задержка -> аудио -> клики ЛКМ заполняют шкалу -> взрыв (звук + тряска + белый экран) -> MainMenu.
/// UI собран процедурно в стиле главного меню (угольно-чёрный, золото, пергамент).
/// </summary>
public class ArtifactOverloadMinigame : MonoBehaviour
{
    [Header("Audio")]
    [Tooltip("Аудио, которое играет после кат-сцены перед стартом мини-игры")]
    public AudioClip preMinigameClip;
    [Tooltip("Опциональный звук клика/разряда при нажатии")]
    public AudioClip clickClip;
    [Tooltip("Аудио взрыва после победы в мини-игре")]
    public AudioClip explosionClip;

    [Header("Timings & Balance")]
    [Tooltip("Задержка после конца кат-сцены перед аудио, сек")]
    public float delayAfterCutscene = 2.0f;
    [Tooltip("Сколько добавляет один клик ЛКМ (0..1)")]
    public float fillPerClick = 0.085f;
    [Tooltip("Насколько быстро шкала спадает, если не кликать (0..1 в секунду)")]
    public float drainPerSecond = 0.22f;
    [Tooltip("Пауза после начала взрыва перед выходом в меню, сек")]
    public float postExplosionDelay = 2.5f;
    [Tooltip("Имя сцены главного меню")]
    public string mainMenuSceneName = "MainMenu";

    [Header("Ending Video")]
    [Tooltip("Первое финальное видео после взрыва (белый экран -> видео -> главное меню). Оставьте пустым, чтобы пропустить его.")]
    public VideoClip endingVideoClip;
    [Tooltip("Второе финальное видео, запускается сразу после окончания первого на том же экране, без мерцания. Если не назначено — просто пропускается.")]
    public VideoClip secondEndingVideoClip;
    [Tooltip("Пропуск каждого финального видео клавишей Space.")]
    public bool allowSkipEndingWithSpace = true;
    [Tooltip("Немного подождать после конца видео перед загрузкой меню, сек")]
    public float delayAfterVideo = 0.5f;

    // Палитра главного меню (MainMenuSceneBuilder): уголь, золото, пергамент, багрянец.
    private static readonly Color Charcoal = new Color(0.051f, 0.047f, 0.055f); // #0D0C0E
    private static readonly Color Gold = new Color(0.784f, 0.635f, 0.361f);    // #C8A25C
    private static readonly Color GoldBright = new Color(0.898f, 0.773f, 0.522f); // #E5C585
    private static readonly Color Parchment = new Color(0.918f, 0.886f, 0.827f);  // #EAE2D3
    private static readonly Color Crimson = new Color(0.431f, 0.149f, 0.169f);    // #6E262B

    private AudioSource audioSource2D;
    private Canvas minigameCanvas;
    private RectTransform canvasRect;
    private RectTransform coreRect;
    private Image coreImage;
    private Image barFrameImage;
    private Image barFillImage;
    private Text progressText;
    private Text titleText;
    private Text hintText;
    private Outline hintGlow;
    private Image flashImage;
    private Image fadeImage;

    // Базовый размер ядра-кристалла (компактная мини-игра)
    private const float coreBaseSize = 110f;

    private float fillAmount = 0f;
    private bool playing = false;
    private bool finished = false;
    private bool explosionPlayed = false; // защита: взрыв только один раз

    /// <summary>Публичный запуск всей цепочки (вызывается из IncubatorRoarCutscene).</summary>
    public void BeginSequence()
    {
        if (playing || finished)
            return;

        playing = true;

        if (audioSource2D == null)
        {
            audioSource2D = GetComponent<AudioSource>();
            if (audioSource2D == null) audioSource2D = gameObject.AddComponent<AudioSource>();
        }

        StartCoroutine(RunSequence());
    }

    private IEnumerator RunSequence()
    {
        // 1) Управление игроком остаётся заблокированным (кат-сцена его не вернула).

        // 2) Задержка после кат-сцены
        yield return new WaitForSeconds(delayAfterCutscene);

        // 3) Пре-аудио перед мини-игрой
        if (preMinigameClip != null)
        {
            audioSource2D.PlayOneShot(preMinigameClip);
            yield return new WaitForSeconds(preMinigameClip.length);
        }

        // 4) Мини-игра
        BuildUI();
        UnlockCursor();

        fillAmount = 0f;
        float pulseTime = 0f;

        while (fillAmount < 1f)
        {
            // Клик ЛКМ заряжает артефакт
            if (Input.GetMouseButtonDown(0))
            {
                fillAmount = Mathf.Clamp01(fillAmount + fillPerClick);

                if (clickClip != null)
                    audioSource2D.PlayOneShot(clickClip);

                // Победа фиксируется сразу после клика — ДО вычитания дрейна,
                // иначе дрейн каждый кадр "съедает" пик и цикл не завершается.
                if (fillAmount >= 1f)
                {
                    UpdateVisuals(pulseTime);
                    break;
                }
            }

            // Без кликов шкала спадает
            fillAmount = Mathf.Clamp01(fillAmount - drainPerSecond * Time.deltaTime);

            UpdateVisuals(pulseTime);
            pulseTime += Time.deltaTime;
            yield return null;
        }

        // 5) 100%: взрыв — звук 1 раз, тряска экрана, белый экран -> затем чёрный -> меню (конец игры)
        HideMinigameUI();

        // Глушим прочие звуки, чтобы взрыв прозвучал чисто и только один раз
        if (audioSource2D != null)
            audioSource2D.Stop();

        if (explosionClip != null && !explosionPlayed)
        {
            explosionPlayed = true;
            audioSource2D.PlayOneShot(explosionClip);
        }

        float waitTime = Mathf.Max(postExplosionDelay, explosionClip != null ? explosionClip.length : 0f);

        // Взрыв: тряска экрана + белый экран с переходом в чёрный
        StartCoroutine(ShakeScreen(0.7f));
        StartCoroutine(FlashAndFade(waitTime));

        yield return new WaitForSeconds(waitTime);

        // 6) Финальные видео: показываются после белого экрана/затемнения, если заданы
        //    (первое, затем сразу второе на том же экране), потом меню.
        if (endingVideoClip != null || secondEndingVideoClip != null)
            yield return StartCoroutine(PlayEndingVideos());

        if (delayAfterVideo > 0f)
            yield return new WaitForSeconds(delayAfterVideo);

        // Конец игры: разблокируем курсор и уходим в главное меню
        UnlockCursor();
        finished = true;
        playing = false;

        if (!string.IsNullOrEmpty(mainMenuSceneName))
            SceneManager.LoadScene(mainMenuSceneName);
        else
            Debug.LogError("[ArtifactOverloadMinigame] mainMenuSceneName не задан — некуда загружать сцену.");
    }

    /// <summary>
    /// Проигрывает до двух финальных видео подряд на весь экран поверх чёрного фона:
    /// сначала endingVideoClip, затем сразу secondEndingVideoClip на том же экране
    /// без мерцания (канвас и RawImage не перестраиваются между клипами).
    /// Не назначенные клипы пропускаются; каждое видео можно пропустить по Space
    /// (allowSkipEndingWithSpace). Звук идёт напрямую в аудиовыход
    /// (VideoAudioOutputMode.Direct) и не глушится через AudioListener.pause.
    /// </summary>
    private IEnumerator PlayEndingVideos()
    {
        RenderTexture renderTex = new RenderTexture(1920, 1080, 0, RenderTextureFormat.ARGB32);
        renderTex.Create();

        // Один экран на оба видео: чёрная подложка (letterbox) + RawImage.
        GameObject videoRootObj = new GameObject("EndingVideoRoot");
        Canvas videoCanvas = videoRootObj.AddComponent<Canvas>();
        videoCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        videoCanvas.sortingOrder = 1000; // выше канваса мини-игры
        videoRootObj.AddComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;

        GameObject bgObj = CreateChild(videoRootObj.transform, "VideoBackground");
        bgObj.AddComponent<CanvasRenderer>();
        Image bgImage = bgObj.AddComponent<Image>();
        bgImage.color = Color.black;
        StretchToFullScreen(bgObj.GetComponent<RectTransform>());

        // RawImage, куда рендерится видео
        GameObject rawObj = CreateChild(videoRootObj.transform, "VideoImage");
        rawObj.AddComponent<CanvasRenderer>();
        RawImage videoImage = rawObj.AddComponent<RawImage>();
        videoImage.texture = renderTex;
        videoImage.color = Color.white;
        RectTransform rawRect = rawObj.GetComponent<RectTransform>();
        RectTransform canvasRt = videoCanvas.GetComponent<RectTransform>();

        VideoPlayer player = videoRootObj.AddComponent<VideoPlayer>();
        player.renderMode = VideoRenderMode.RenderTexture;
        player.targetTexture = renderTex;
        player.playOnAwake = false;
        player.isLooping = false;
        player.waitForFirstFrame = true;
        player.audioOutputMode = VideoAudioOutputMode.Direct; // звук видео напрямую в аудиовыход

        VideoClip[] clips = { endingVideoClip, secondEndingVideoClip };
        foreach (VideoClip clip in clips)
        {
            if (clip == null) continue; // неназначенное видео просто пропускается
            yield return PlayClipOnScreen(player, clip, rawRect, canvasRt);
        }

        player.Stop();
        renderTex.Release();
        Destroy(renderTex);
        Destroy(videoRootObj);
    }

    /// <summary>
    /// Проигрывает один клип на уже созданном экране (без перестроения — нет мерцания).
    /// Ждёт конца видео или пропуска по Space, затем останавливает плеер.
    /// </summary>
    private IEnumerator PlayClipOnScreen(VideoPlayer player, VideoClip clip, RectTransform rawRect, RectTransform canvasRt)
    {
        // Сохраняем пропорции: вписываем видео в экран (letterbox на чёрном фоне)
        float videoAspect = (float)clip.width / Mathf.Max(1f, clip.height);
        float screenAspect = canvasRt.rect.width / Mathf.Max(1f, canvasRt.rect.height);
        if (!Mathf.Approximately(videoAspect, screenAspect))
        {
            rawRect.anchorMin = Vector2.one * 0.5f;
            rawRect.anchorMax = Vector2.one * 0.5f;
            if (videoAspect > screenAspect)
                rawRect.sizeDelta = new Vector2(canvasRt.rect.width, canvasRt.rect.width / videoAspect);
            else
                rawRect.sizeDelta = new Vector2(canvasRt.rect.height * videoAspect, canvasRt.rect.height);
        }
        else
        {
            StretchToFullScreen(rawRect);
        }

        player.clip = clip;
        player.Play();

        // Ждём, пока видео действительно запустится (можно пропустить и не дождавшись старта)
        float startTimeout = Time.realtimeSinceStartup + 10f;
        bool skipped = false;
        while (!player.isPlaying && !player.isPaused && Time.realtimeSinceStartup < startTimeout)
        {
            if (allowSkipEndingWithSpace && Input.GetKeyDown(KeyCode.Space)) { skipped = true; break; }
            yield return null;
        }

        // ...и пока оно играет (или пока его не пропустят по Space)
        if (!skipped)
        {
            while (player.isPlaying)
            {
                if (allowSkipEndingWithSpace && Input.GetKeyDown(KeyCode.Space)) break;
                yield return null;
            }
        }

        player.Stop();
    }

    /// <summary>Тряска экрана: дёргает RectTransform канваса с затуханием.</summary>
    private IEnumerator ShakeScreen(float duration)
    {
        Vector2 originalPos = canvasRect != null ? canvasRect.anchoredPosition : Vector2.zero;
        float t = 0f;

        while (t < duration && canvasRect != null)
        {
            t += Time.deltaTime;
            float falloff = 1f - (t / duration); // затухание тряски
            float amplitude = 26f * falloff * falloff;
            canvasRect.anchoredPosition = originalPos +
                new Vector2(Random.Range(-amplitude, amplitude), Random.Range(-amplitude, amplitude));
            yield return null;
        }

        if (canvasRect != null)
            canvasRect.anchoredPosition = originalPos;
    }

    /// <summary>Взрыв визуально: резкий белый экран, затем плавный переход в чёрный.</summary>
    private IEnumerator FlashAndFade(float duration)
    {
        // Белый экран появляется мгновенно и держится на пике тряски
        flashImage.gameObject.SetActive(true);
        flashImage.color = new Color(1f, 1f, 1f, 1f);

        float whiteHoldTime = Mathf.Min(0.55f, duration * 0.35f);
        float t = 0f;
        while (t < whiteHoldTime)
        {
            t += Time.deltaTime;
            // Лёгкое мерцание белого на пике взрыва
            flashImage.color = new Color(1f, 1f, 1f, 1f - Mathf.Sin(t * 40f) * 0.08f);
            yield return null;
        }

        // Белый уходит, revealing чёрное затемнение
        float fadeTime = Mathf.Max(0.1f, duration - whiteHoldTime - 0.4f);

        // Белый -> прозрачный (под ним уже чёрный)
        fadeImage.gameObject.SetActive(true);
        fadeImage.color = new Color(0f, 0f, 0f, 1f);

        t = 0f;
        float whiteFadeTime = Mathf.Min(0.6f, duration * 0.25f);
        while (t < whiteFadeTime)
        {
            t += Time.deltaTime;
            Color c = flashImage.color;
            c.a = Mathf.Lerp(1f, 0f, t / whiteFadeTime);
            flashImage.color = c;
            yield return null;
        }
        flashImage.gameObject.SetActive(false);

        // Чёрный экран остаётся до конца (уже непрозрачный)
        float remaining = Mathf.Max(0f, duration - whiteHoldTime - whiteFadeTime);
        if (remaining > 0f)
            yield return new WaitForSeconds(remaining);
    }

    /// <summary>Обновление визуала ядра/шкалы/текстов.</summary>
    private void UpdateVisuals(float pulseTime)
    {
        // Цвет кристалла: холодный сапфир -> раскалённый бело-золотой (артефакт перегревается)
        Color sapphire = new Color(0.16f, 0.34f, 0.9f);
        Color overheat = new Color(1f, 0.92f, 0.6f);
        coreImage.color = Color.Lerp(sapphire, overheat, fillAmount);

        // Пульсация кристалла (сильнее при высоком заполнении)
        float pulse = Mathf.Sin(pulseTime * Mathf.PI * (2f + fillAmount * 6f)) * (0.04f + fillAmount * 0.12f);
        float size = coreBaseSize + pulse * coreBaseSize;
        coreRect.sizeDelta = new Vector2(size, size);

        // Тряска кристалла по мере заполнения
        float shake = fillAmount * 6f;
        coreRect.anchoredPosition = new Vector2(0f, 30f) +
            new Vector2(Random.Range(-shake, shake), Random.Range(-shake, shake));

        // Шкала: синее заполнение с золотым отливом к финалу
        if (barFillImage != null)
        {
            barFillImage.fillAmount = fillAmount;
            barFillImage.color = Color.Lerp(new Color(0.2f, 0.42f, 0.95f), GoldBright, fillAmount * 0.55f);
        }

        if (progressText != null)
            progressText.text = Mathf.RoundToInt(fillAmount * 100f) + "%";

        // Пульс золотого свечения заголовка/подсказки — как titleGlow в главном меню
        float glowAlpha = 0.22f + 0.18f * (0.5f + 0.5f * Mathf.Sin(pulseTime * 1.4f));
        if (hintGlow != null)
        {
            Color c = hintGlow.effectColor;
            c.a = glowAlpha;
            c.r = Mathf.Lerp(Gold.r, GoldBright.r, fillAmount);
            c.g = Mathf.Lerp(Gold.g, GoldBright.g, fillAmount);
            c.b = Mathf.Lerp(Gold.b, GoldBright.b, fillAmount);
            hintGlow.effectColor = c;
        }

        // Подсказка подрагивает багрянцем при приближении к перегрузке
        if (hintText != null)
            hintText.color = Color.Lerp(Parchment, new Color(0.95f, 0.45f, 0.4f), fillAmount * 0.6f);
    }

    /// <summary>Разблокировка курсора мыши.</summary>
    private static void UnlockCursor()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    /// <summary>Процедурное построение всего 2D UI мини-игры в стиле главного меню.</summary>
    private void BuildUI()
    {
        DestroyUI();

        GameObject canvasObj = new GameObject("ArtifactMinigameCanvas");
        minigameCanvas = canvasObj.AddComponent<Canvas>();
        minigameCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        minigameCanvas.sortingOrder = 900;
        canvasRect = canvasObj.GetComponent<RectTransform>();
        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);

        // --- Тёмная виньетка в стиле меню: угольный градиент по краям ---
        GameObject vignetteObj = CreateChild(canvasObj.transform, "Vignette");
        vignetteObj.AddComponent<CanvasRenderer>();
        Image vignette = vignetteObj.AddComponent<Image>();
        vignette.color = new Color(Charcoal.r, Charcoal.g, Charcoal.b, 0.6f);
        StretchToFullScreen(vignetteObj.GetComponent<RectTransform>());

        // --- Центральный блок ---
        GameObject centerObj = CreateChild(canvasObj.transform, "CenterBlock");
        StretchToFullScreen(centerObj.GetComponent<RectTransform>());

        // Заголовок мини-игры (как заголовок меню: пергамент + золотое свечение)
        titleText = CreateText(centerObj.transform, "TitleText", "АРТЕФАКТ ХРАНИТЕЛЯ", 30, Parchment);
        RectTransform titleRect = titleText.GetComponent<RectTransform>();
        titleRect.anchoredPosition = new Vector2(0f, 95f);
        titleRect.sizeDelta = new Vector2(700f, 40f);
        titleText.alignment = TextAnchor.MiddleCenter;
        titleText.fontStyle = FontStyle.Bold;
        Outline titleGlowOutline = titleText.gameObject.AddComponent<Outline>();
        titleGlowOutline.effectColor = new Color(GoldBright.r, GoldBright.g, GoldBright.b, 0.32f);
        titleGlowOutline.effectDistance = new Vector2(2f, -2f);

        // Кристаллический шестиугольник артефакта (с кольцами)
        GameObject coreObj = CreateChild(centerObj.transform, "Core");
        coreRect = coreObj.AddComponent<RectTransform>();
        coreRect.sizeDelta = new Vector2(coreBaseSize, coreBaseSize);
        coreRect.anchoredPosition = new Vector2(0f, 30f);
        coreObj.AddComponent<CanvasRenderer>();
        coreImage = coreObj.AddComponent<Image>();
        coreImage.color = new Color(0.16f, 0.34f, 0.9f);
        coreImage.sprite = BuildCrystalSprite();

        // Полоса прогресса: тёмная обсидиановая плашка + золотая рамка + синее заполнение
        GameObject barPanelObj = CreateChild(centerObj.transform, "BarPanel");
        RectTransform barPanelRect = barPanelObj.AddComponent<RectTransform>();
        barPanelRect.sizeDelta = new Vector2(330f, 40f);
        barPanelRect.anchoredPosition = new Vector2(0f, -60f);
        barPanelObj.AddComponent<CanvasRenderer>();
        Image barPanel = barPanelObj.AddComponent<Image>();
        barPanel.color = new Color(Charcoal.r + 0.03f, Charcoal.g + 0.03f, Charcoal.b + 0.04f, 0.95f);
        Outline barPanelOutline = barPanelObj.AddComponent<Outline>();
        barPanelOutline.effectColor = new Color(Gold.r, Gold.g, Gold.b, 0.35f);
        barPanelOutline.effectDistance = new Vector2(1.5f, -1.5f);

        GameObject barBgObj = CreateChild(barPanelObj.transform, "BarBackground");
        RectTransform barBgRect = barBgObj.AddComponent<RectTransform>();
        barBgRect.sizeDelta = new Vector2(300f, 18f);
        barBgRect.anchoredPosition = new Vector2(0f, 0f);
        barBgObj.AddComponent<CanvasRenderer>();
        Image barBg = barBgObj.AddComponent<Image>();
        barBg.color = new Color(0.055f, 0.055f, 0.08f, 0.95f);

        GameObject barFillObj = CreateChild(barPanelObj.transform, "BarFill");
        RectTransform barFillRect = barFillObj.AddComponent<RectTransform>();
        barFillRect.sizeDelta = new Vector2(300f, 18f);
        barFillRect.anchoredPosition = new Vector2(0f, 0f);
        barFillObj.AddComponent<CanvasRenderer>();
        barFillImage = barFillObj.AddComponent<Image>();
        barFillImage.type = Image.Type.Filled;
        barFillImage.fillMethod = Image.FillMethod.Horizontal;
        barFillImage.fillOrigin = (int)Image.OriginHorizontal.Left;
        barFillImage.fillAmount = 0f;
        barFillImage.color = new Color(0.2f, 0.42f, 0.95f);

        // Рамка-обводка полосы (золото, как Outline плашек меню)
        barFrameImage = null; // рамка реализована через Outline на barPanel

        // Проценты на шкале
        progressText = CreateText(barPanelObj.transform, "ProgressText", "0%", 16, Parchment);
        RectTransform progressRect = progressText.GetComponent<RectTransform>();
        progressRect.anchoredPosition = new Vector2(0f, 0f);
        progressRect.sizeDelta = new Vector2(300f, 18f);
        progressText.alignment = TextAnchor.MiddleCenter;

        // Разделитель-орнамент под шкалой (тонкая золотая линия, как DividerOrnament меню)
        GameObject dividerObj = CreateChild(centerObj.transform, "Divider");
        RectTransform dividerRect = dividerObj.AddComponent<RectTransform>();
        dividerRect.sizeDelta = new Vector2(260f, 2f);
        dividerRect.anchoredPosition = new Vector2(0f, -92f);
        dividerObj.AddComponent<CanvasRenderer>();
        Image divider = dividerObj.AddComponent<Image>();
        divider.color = new Color(Gold.r, Gold.g, Gold.b, 0.5f);

        // Крупная подсказка (пергамент + пульсирующее золотое свечение)
        hintText = CreateText(centerObj.transform, "HintText", "КЛИКАЙТЕ ЛКМ ДЛЯ ПЕРЕГРУЗКИ АРТЕФАКТА!", 22, Parchment);
        RectTransform hintRect = hintText.GetComponent<RectTransform>();
        hintRect.anchoredPosition = new Vector2(0f, -120f);
        hintRect.sizeDelta = new Vector2(900f, 40f);
        hintText.alignment = TextAnchor.MiddleCenter;
        hintText.fontStyle = FontStyle.Bold;
        hintGlow = hintText.gameObject.AddComponent<Outline>();
        hintGlow.effectColor = new Color(GoldBright.r, GoldBright.g, GoldBright.b, 0.32f);
        hintGlow.effectDistance = new Vector2(2f, -2f);

        // --- Взрыв: белый экран (Flash) ---
        GameObject flashObj = CreateChild(canvasObj.transform, "Flash");
        flashObj.AddComponent<CanvasRenderer>();
        flashImage = flashObj.AddComponent<Image>();
        flashImage.color = new Color(1f, 1f, 1f, 1f);
        StretchToFullScreen(flashObj.GetComponent<RectTransform>());
        flashObj.SetActive(false);

        // --- Затемнение (Fade to Black) ---
        GameObject fadeObj = CreateChild(canvasObj.transform, "FadeToBlack");
        fadeObj.AddComponent<CanvasRenderer>();
        fadeImage = fadeObj.AddComponent<Image>();
        fadeImage.color = new Color(0f, 0f, 0f, 0f);
        StretchToFullScreen(fadeObj.GetComponent<RectTransform>());
        fadeObj.SetActive(false);
    }

    /// <summary>Прячет элементы мини-игры, оставляя canvas для взрыва (вспышка/тряска/затемнение).</summary>
    private void HideMinigameUI()
    {
        Transform center = minigameCanvas != null ? minigameCanvas.transform.Find("CenterBlock") : null;
        if (center != null)
            center.gameObject.SetActive(false);

        Transform vignette = minigameCanvas != null ? minigameCanvas.transform.Find("Vignette") : null;
        if (vignette != null)
            vignette.gameObject.SetActive(false);
    }

    private void DestroyUI()
    {
        if (minigameCanvas != null)
        {
            Destroy(minigameCanvas.gameObject);
            minigameCanvas = null;
            canvasRect = null;
        }
    }

    /// <summary>Создаёт дочерний GameObject под RectTransform-родителем.</summary>
    private static GameObject CreateChild(Transform parent, string name)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        return obj;
    }

    /// <summary>Создаёт UI Text со стандартным шрифтом.</summary>
    private static Text CreateText(Transform parent, string name, string content, int size, Color color)
    {
        GameObject obj = CreateChild(parent, name);
        obj.AddComponent<CanvasRenderer>();
        Text text = obj.AddComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.text = content;
        text.fontSize = size;
        text.color = color;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        return text;
    }

    /// <summary>Растягивает RectTransform на весь экран.</summary>
    private static void StretchToFullScreen(RectTransform rt)
    {
        if (rt == null) return;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    /// <summary>
    /// Процедурный спрайт кристалла: шестиугольник с огранёнными гранями
    /// (светлые/тёмные фасеты от центра, яркие рёбра) и двумя тонкими кольцами вокруг.
    /// </summary>
    private static Sprite BuildCrystalSprite()
    {
        int size = 256;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Vector2 center = new Vector2(size * 0.5f, size * 0.5f);

        float hexRadius = 52f;      // радиус шестиугольника (вершиной вверх)
        float edgeHighlight = 2.2f; // ширина яркой кромки фасета

        // Кольца: два тонких наклонных эллипса, как у Юпитера/Сатурна
        float ringRadiusX = 108f;
        float ringRadiusY = 40f;
        float ring2RadiusX = 92f;
        float ring2RadiusY = 33f;
        float ringThickness = 4.5f;
        float ringTiltDeg = -16f;
        float sinT = Mathf.Sin(ringTiltDeg * Mathf.Deg2Rad);
        float cosT = Mathf.Cos(ringTiltDeg * Mathf.Deg2Rad);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Vector2 p = new Vector2(x, y) - center;
                Color c = new Color(1f, 1f, 1f, 0f);

                // --- Кольца (рисуются только над/под кристаллом, "за" ним) ---
                float rx = p.x * cosT + p.y * sinT;
                float ry = -p.x * sinT + p.y * cosT;

                float e1 = (rx * rx) / (ringRadiusX * ringRadiusX) + (ry * ry) / (ringRadiusY * ringRadiusY);
                float e1i = (rx * rx) / ((ringRadiusX - ringThickness) * (ringRadiusX - ringThickness))
                    + (ry * ry) / (Mathf.Max(1f, ringRadiusY - ringThickness) * Mathf.Max(1f, ringRadiusY - ringThickness));
                if (e1 <= 1f && e1i >= 1f && Mathf.Abs(p.y) > hexRadius * 0.95f)
                    c = new Color(0.75f, 0.85f, 1f, 0.55f);

                float e2 = (rx * rx) / (ring2RadiusX * ring2RadiusX) + (ry * ry) / (ring2RadiusY * ring2RadiusY);
                float e2i = (rx * rx) / ((ring2RadiusX - ringThickness) * (ring2RadiusX - ringThickness))
                    + (ry * ry) / (Mathf.Max(1f, ring2RadiusY - ringThickness) * Mathf.Max(1f, ring2RadiusY - ringThickness));
                if (e2 <= 1f && e2i >= 1f && Mathf.Abs(p.y) > hexRadius * 0.95f)
                    c = new Color(0.6f, 0.75f, 1f, 0.4f);

                // --- Огранённый шестиугольник ---
                float boundary = HexDistance(p, hexRadius);
                if (boundary <= 1f)
                {
                    // Сектор фасета: 6 граней от центра (вершины гекса через 60°)
                    float sector = (Mathf.Atan2(p.y, p.x) * Mathf.Rad2Deg + 90f + 360f) % 60f; // 0..60 внутри фасета
                    float facetPos = sector / 60f; // 0 у ребра, 0.5 середина фасета

                    // Базовый оттенок фасета: чередование светлых/тёмных граней
                    int facetIndex = Mathf.FloorToInt((Mathf.Atan2(p.y, p.x) * Mathf.Rad2Deg + 90f + 360f) / 60f) % 6;
                    bool lightFacet = facetIndex % 2 == 0;

                    // Внутренняя глубина фасета: ярче у центра и у рёбер — эффект огранки
                    float depth = 1f - boundary; // 0 у кромки, 1 в центре
                    float facetShade = lightFacet
                        ? Mathf.Lerp(0.55f, 1f, depth)
                        : Mathf.Lerp(0.3f, 0.7f, depth);

                    // Блик на "полудороге" фасета — как отражение света на грани кристалла
                    float specular = Mathf.Clamp01(1f - Mathf.Abs(facetPos - 0.35f) * 3.2f) * 0.35f;

                    // Итоговый белый тон фасета (цвет задаёт coreImage.color)
                    float tone = Mathf.Clamp01(facetShade + specular);

                    // Яркая кромка кристалла (резкие грани, "стекло")
                    float edge = Mathf.Clamp01((1f - boundary) / 0.05f);
                    float edgeGlow = Mathf.Clamp01((1f - boundary) / (edgeHighlight / hexRadius)) * 0.5f;

                    float alpha = 0.9f + edgeGlow * 0.1f;
                    c = new Color(tone, tone, tone, alpha);

                    // Рёбра между фасетами — тонкие светлые линии огранки
                    float edgeLine = Mathf.Clamp01(1f - Mathf.Min(facetPos, 1f - facetPos) * 60f / 1.6f);
                    if (edgeLine > 0f)
                        c = new Color(Mathf.Min(1f, c.r + edgeLine * 0.4f), Mathf.Min(1f, c.g + edgeLine * 0.4f), Mathf.Min(1f, c.b + edgeLine * 0.45f), c.a);

                    // Мягкое свечение к центру кристалла
                    float coreGlow = Mathf.Clamp01(1f - p.magnitude / hexRadius) * 0.6f;
                    if (coreGlow > 0f)
                        c = Color.Lerp(c, Color.white, coreGlow * 0.35f);
                }

                tex.SetPixel(x, y, c);
            }
        }
        tex.Apply();
        tex.wrapMode = TextureWrapMode.Clamp;

        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    /// <summary>Нормализованное расстояние точки до правильного шестиугольника: &lt;= 1 — внутри.</summary>
    private static float HexDistance(Vector2 p, float radius)
    {
        // Гексагон вершиной вверх/вниз
        float q = Mathf.Abs(p.x);
        float r = Mathf.Abs(p.y);
        float k = Mathf.Sqrt(3f) / 2f;
        float boundary = Mathf.Max(q / k + r * 0.5f, r);
        return boundary / radius;
    }
}
