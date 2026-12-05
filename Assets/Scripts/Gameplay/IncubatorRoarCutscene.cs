using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

/// <summary>
/// Кат-сцена "Монстр вырывается из инкубатора и ревёт".
/// Отключает управление игроком, переключает камеру, играет анимацию рёва,
/// трясёт камеру, запускает VFX и обрушивает камни, затем возвращает управление.
/// Только стандартный UnityEngine API.
/// </summary>
public class IncubatorRoarCutscene : MonoBehaviour
{
    [Header("Monster")]
    [Tooltip("Animator монстра")]
    public Animator monsterAnimator;
    [Tooltip("Имя триггер-параметра анимации рёва")]
    public string roarTriggerName = "Roar";

    [Header("Camera")]
    [Tooltip("Камера кат-сцены")]
    public Camera cutsceneCamera;
    [Tooltip("Точка/голова монстра, куда смотрит кама кат-сцены")]
    public Transform cameraTarget;

    [Header("Player")]
    [Tooltip("Скрипт управления игрока (отключается на время кат-сцены)")]
    public MonoBehaviour playerController;
    [Tooltip("Камера игрока (возвращается после кат-сцены)")]
    public Camera playerCamera;

    [Header("Audio")]
    public AudioClip roarClip;

    [Header("VFX")]
    [Tooltip("Искры/осколки/дым при вырывании из инкубатора")]
    public ParticleSystem[] incubatorVfx;

    [Header("Falling Rocks")]
    [Tooltip("Камни/обломки: при рёве isKinematic = false + лёгкий толчок вниз")]
    public Rigidbody[] fallingRocks;
    [Tooltip("Сила толчка вниз")]
    public float rockPushForce = 2f;

    [Header("Timings")]
    [Tooltip("Задержка перед началом рёва, сек")]
    public float startDelay = 0.5f;
    [Tooltip("Задержка от запуска анимации до открытия пасти и тряски, сек")]
    public float roarShakeDelay = 0.6f;
    [Tooltip("Длительность тряски камеры, сек")]
    public float shakeDuration = 2.5f;
    [Tooltip("Сила тряски камеры")]
    public float shakeIntensity = 0.25f;
    [Tooltip("Общая длительность кат-сцены, сек")]
    public float totalCutsceneDuration = 5f;

    [Header("Camera Move")]
    [Tooltip("Наезд камеры вперёд к цели, единицы")]
    public float cameraDollyAmount = 1.2f;
    [Tooltip("Скорость плавного слежения камеры за целью")]
    public float cameraSmoothSpeed = 4f;

    [Header("Intro Video")]
    [Tooltip("Видеоролик, который проигрывается перед 3D-кат-сценой")]
    public VideoClip introVideoClip;
    [Tooltip("Разрешить пропуск видео нажатием клавиши")]
    public bool allowSkipWithKey = true;
    [Tooltip("Клавиша пропуска видео")]
    public KeyCode skipKey = KeyCode.Space;

    [Header("Final Minigame")]
    [Tooltip("Финальная 2D мини-игра перегрузки артефакта (запускается вместо возврата управления игроку)")]
    public ArtifactOverloadMinigame finalMinigame;

    [Header("Trigger")]
    [Tooltip("Запустить автоматически при входе игрока в триггер")]
    public bool playOnTriggerEnter = true;

    private bool alreadyPlayed = false;
    private bool playing = false;
    private Vector3 cutsceneCamBasePos;
    private AudioSource roarAudioSource;

    /// <summary>Публичный запуск кат-сцены (можно вызвать из любого скрипта).</summary>
    public void StartCutscene()
    {
        if (playing || alreadyPlayed)
            return;

        alreadyPlayed = true;
        playing = true;

        // Если AudioSource не назначен вручную — получаем/создаём автоматически.
        if (roarAudioSource == null)
        {
            roarAudioSource = GetComponent<AudioSource>();
            if (roarAudioSource == null) roarAudioSource = gameObject.AddComponent<AudioSource>();
        }

        StartCoroutine(IntroThenCutscene());
    }

    /// <summary>Сначала видео (если назначено), затем сразу 3D-кат-сцена без паузы.</summary>
    private IEnumerator IntroThenCutscene()
    {
        if (introVideoClip != null)
            yield return StartCoroutine(PlayIntroVideo());

        // Сразу, без паузы, запускаем основную 3D-кат-сцену.
        yield return StartCoroutine(RunCutscene());
    }

    /// <summary>Проигрывает интро-видео на весь экран поверх всего UI. Возвращает управление по окончании или пропуску.</summary>
    private IEnumerator PlayIntroVideo()
    {
        // --- Пауза игры: отключаем игрока, глушим фоновый звук ---
        if (playerController != null)
            playerController.enabled = false;

        AudioListener.pause = true;
        Cursor.visible = false;

        // --- Полноэкранный RawImage поверх Overlay Canvas с чёрным фоном ---
        Canvas canvas = new GameObject("IntroVideoCanvas").AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000;

        GameObject bgObj = new GameObject("IntroVideoBackground");
        bgObj.transform.SetParent(canvas.transform, false);
        Image bgImage = bgObj.AddComponent<Image>();
        bgImage.color = Color.black;
        StretchToFullScreen(bgObj.GetComponent<RectTransform>());

        RenderTexture renderTexture = new RenderTexture(1920, 1080, 0);

        GameObject videoObj = new GameObject("IntroVideoPlayer");
        videoObj.transform.SetParent(canvas.transform, false);
        RawImage rawImage = videoObj.AddComponent<RawImage>();
        rawImage.texture = renderTexture;
        StretchToFullScreen(videoObj.GetComponent<RectTransform>());

        VideoPlayer videoPlayer = videoObj.AddComponent<VideoPlayer>();
        videoPlayer.playOnAwake = false;
        videoPlayer.renderMode = VideoRenderMode.RenderTexture;
        videoPlayer.targetTexture = renderTexture;
        // Звук видео идёт напрямую, минуя AudioListener.pause
        videoPlayer.audioOutputMode = VideoAudioOutputMode.Direct;
        videoPlayer.clip = introVideoClip;
        videoPlayer.Prepare();

        // Ждём подготовки видео
        while (!videoPlayer.isPrepared)
            yield return null;

        videoPlayer.Play();

        // Ждём окончания или пропуска
        bool finished = false;
        videoPlayer.loopPointReached += vp => finished = true;

        while (!finished && videoPlayer.isPlaying)
        {
            if (allowSkipWithKey && Input.GetKeyDown(skipKey))
                finished = true;
            yield return null;
        }

        // --- Cleanup: удаляем видео, canvas и возвращаем звук ---
        videoPlayer.Stop();
        Destroy(videoPlayer);
        Destroy(renderTexture);
        Destroy(canvas.gameObject);

        AudioListener.pause = false;

        yield return null;
    }

    /// <summary>Растягивает RectTransform на весь экран (якоря/смещения в ноль).</summary>
    private static void StretchToFullScreen(RectTransform rt)
    {
        if (rt == null) return;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    private IEnumerator RunCutscene()
    {
        // --- Подготовка: отключаем игрока, включаем камеру кат-сцены ---
        if (playerController != null)
            playerController.enabled = false;

        if (playerCamera != null)
            playerCamera.gameObject.SetActive(false);

        if (cutsceneCamera != null)
        {
            cutsceneCamBasePos = cutsceneCamera.transform.position;
            cutsceneCamera.gameObject.SetActive(true);
        }

        Time.timeScale = 1f;

        float elapsed = 0f;
        bool roarStarted = false;
        bool shakeStarted = false;
        bool vfxStarted = false;
        bool rocksDropped = false;
        float shakeElapsed = 0f;

        Vector3 shakeOffset = Vector3.zero;

        while (elapsed < totalCutsceneDuration)
        {
            elapsed += Time.deltaTime;

            // --- Плавное слежение камеры за целью + лёгкий наезд вперёд ---
            if (cutsceneCamera != null && cameraTarget != null)
            {
                float dollyT = Mathf.Clamp01(elapsed / totalCutsceneDuration);
                Vector3 dollyDir = (cameraTarget.position - cutsceneCamBasePos).normalized;
                Vector3 desiredPos = cutsceneCamBasePos + dollyDir * (cameraDollyAmount * dollyT);

                shakeOffset = shakeStarted && shakeElapsed < shakeDuration
                    ? Random.insideUnitSphere * shakeIntensity
                    : Vector3.zero;

                cutsceneCamera.transform.position = Vector3.Lerp(
                    cutsceneCamera.transform.position, desiredPos, cameraSmoothSpeed * Time.deltaTime)
                    + shakeOffset;

                Quaternion lookRot = Quaternion.LookRotation(cameraTarget.position - cutsceneCamera.transform.position);
                cutsceneCamera.transform.rotation = Quaternion.Slerp(
                    cutsceneCamera.transform.rotation, lookRot, cameraSmoothSpeed * Time.deltaTime);
            }

            // --- Задержка перед началом рёва ---
            if (!roarStarted && elapsed >= startDelay)
            {
                roarStarted = true;

                if (monsterAnimator != null && !string.IsNullOrEmpty(roarTriggerName))
                    monsterAnimator.SetTrigger(roarTriggerName);

                // Звук рёва — ровно в момент начала рёва монстра.
                if (roarAudioSource != null && roarClip != null)
                    roarAudioSource.PlayOneShot(roarClip);
            }

            // --- Задержка от старта анимации до открытия пасти / тряски / звука / VFX ---
            if (roarStarted && !shakeStarted && elapsed >= startDelay + roarShakeDelay)
            {
                shakeStarted = true;
                shakeElapsed = 0f;

                // VFX вырывания из инкубатора
                if (!vfxStarted)
                {
                    vfxStarted = true;
                    if (incubatorVfx != null)
                    {
                        for (int i = 0; i < incubatorVfx.Length; i++)
                        {
                            if (incubatorVfx[i] != null)
                                incubatorVfx[i].Play();
                        }
                    }
                }

                // Обрушение камней с потолка
                if (!rocksDropped)
                {
                    rocksDropped = true;
                    if (fallingRocks != null)
                    {
                        for (int i = 0; i < fallingRocks.Length; i++)
                        {
                            Rigidbody rb = fallingRocks[i];
                            if (rb != null)
                            {
                                rb.isKinematic = false;
                                rb.AddForce(Vector3.down * rockPushForce, ForceMode.Impulse);
                            }
                        }
                    }
                }
            }

            if (shakeStarted)
                shakeElapsed += Time.deltaTime;

            yield return null;
        }

        EndCutscene();
    }

    private void EndCutscene()
    {
        // --- Финал: вместо возврата управления запускаем мини-игру перегрузки артефакта ---
        if (finalMinigame == null)
            finalMinigame = GetComponent<ArtifactOverloadMinigame>();

        if (finalMinigame != null)
        {
            // Управление игроком остаётся заблокированным; камеру возвращаем, чтобы сцена была видна.
            if (cutsceneCamera != null)
                cutsceneCamera.gameObject.SetActive(false);

            if (playerCamera != null)
                playerCamera.gameObject.SetActive(true);

            playing = false;
            finalMinigame.BeginSequence();
            return;
        }

        // Возвращаем камеру игрока и управление
        if (cutsceneCamera != null)
            cutsceneCamera.gameObject.SetActive(false);

        if (playerCamera != null)
            playerCamera.gameObject.SetActive(true);

        if (playerController != null)
            playerController.enabled = true;

        playing = false;
    }

    /// <summary>Запуск по триггеру при входе игрока (один раз).</summary>
    private void OnTriggerEnter(Collider other)
    {
        if (!playOnTriggerEnter || alreadyPlayed)
            return;

        if (other.CompareTag("Player"))
            StartCutscene();
    }
}
