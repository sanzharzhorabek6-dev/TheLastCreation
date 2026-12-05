using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Video;

/// <summary>
/// Зона-триггер: при входе игрока отключает управление, показывает видео
/// (одно или два подряд) на полноэкранном Overlay Canvas и затем
/// загружает следующую сцену. Вешается на любой объект с BoxCollider.
/// </summary>
[RequireComponent(typeof(BoxCollider))]
public class VideoZoneTrigger : MonoBehaviour
{
    [Header("Видео и следующая сцена")]
    public VideoClip firstVideoClip;              // первое видео
    public VideoClip secondVideoClip;             // второе видео (играет сразу после первого; null — пропускается)
    public string nextSceneName = "Level_2";      // точное имя сцены из Build Settings
    public bool allowSkipWithSpace = true;        // пропуск каждого видео по нажатию Space

    bool isTriggered;

    void Reset()
    {
        SetupCollider();
    }

    void Awake()
    {
        SetupCollider();
    }

    void SetupCollider()
    {
        var collider = GetComponent<BoxCollider>();
        if (collider == null) return;
        collider.isTrigger = true;
        if (collider.size == Vector3.zero || collider.size == Vector3.one)
            collider.size = new Vector3(3f, 3f, 3f);
    }

    void OnDrawGizmos()
    {
        var collider = GetComponent<BoxCollider>();
        if (collider == null) return;

        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.color = new Color(0f, 1f, 0f, 0.35f);
        Gizmos.DrawCube(collider.center, collider.size);
        Gizmos.color = new Color(0f, 1f, 0f, 0.9f);
        Gizmos.DrawWireCube(collider.center, collider.size);
    }

    void OnTriggerEnter(Collider other)
    {
        if (isTriggered) return;
        if (!(other.CompareTag("Player") || other.GetComponentInParent<CharacterController>() != null)) return;

        isTriggered = true;

        var cc = other.GetComponentInParent<CharacterController>();
        if (cc != null) cc.enabled = false;

        // Отключаем MonoBehaviour-контроллеры игрока (PlayerController и т.п.).
        var playerRoot = cc != null ? cc.gameObject : other.gameObject;
        foreach (var mb in playerRoot.GetComponentsInParent<MonoBehaviour>())
        {
            if (mb is VideoZoneTrigger) continue;
            if (mb is PlayerController || mb is ThirdPersonCamera || mb is PlayerHealth)
                mb.enabled = false;
        }

        StartCoroutine(PlayVideosAndLoadScene());
    }

    IEnumerator PlayVideosAndLoadScene()
    {
        // Пауза посторонних звуков.
        AudioListener.pause = true;

        // --- Экранный Overlay Canvas с чёрным фоном ---
        var canvasGo = new GameObject("VideoCanvas");
        canvasGo.transform.SetParent(null);
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000;

        var scaler = canvasGo.AddComponent<UnityEngine.UI.CanvasScaler>();
        scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);

        var bgGo = new GameObject("BlackBackground", typeof(Image));
        bgGo.transform.SetParent(canvasGo.transform, false);
        var bgImage = bgGo.GetComponent<Image>();
        bgImage.color = Color.black;
        StretchToParent(bgGo.GetComponent<RectTransform>());

        var videoGo = new GameObject("VideoImage", typeof(RawImage));
        videoGo.transform.SetParent(canvasGo.transform, false);
        var rawImage = videoGo.GetComponent<RawImage>();
        StretchToParent(videoGo.GetComponent<RectTransform>());

        // --- VideoPlayer + AudioSource для звука видео ---
        var audioGo = new GameObject("VideoAudioSource");
        var audioSource = audioGo.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        // Звук видео играет чисто, несмотря на AudioListener.pause.
        audioSource.ignoreListenerPause = true;

        var videoPlayer = audioGo.AddComponent<VideoPlayer>();
        videoPlayer.playOnAwake = false;
        videoPlayer.waitForFirstFrame = true;
        videoPlayer.source = VideoSource.VideoClip;
        videoPlayer.audioOutputMode = VideoAudioOutputMode.AudioSource;
        videoPlayer.SetTargetAudioSource(0, audioSource);
        videoPlayer.renderMode = VideoRenderMode.RenderTexture;

        RenderTexture rt = null;

        if (firstVideoClip != null)
        {
            rt = PlayClip(videoPlayer, firstVideoClip, rawImage, rt);
            yield return WaitForClipEnd(videoPlayer);
        }

        if (secondVideoClip != null)
        {
            rt = PlayClip(videoPlayer, secondVideoClip, rawImage, rt);
            yield return WaitForClipEnd(videoPlayer);
        }

        if (rt != null) RenderTexture.ReleaseTemporary(rt);

        Destroy(audioGo);
        Destroy(canvasGo);

        AudioListener.pause = false;
        SceneManager.LoadScene(nextSceneName);
    }

    RenderTexture PlayClip(VideoPlayer videoPlayer, VideoClip clip, RawImage rawImage, RenderTexture currentRt)
    {
        videoPlayer.clip = clip;

        // Разрешение RenderTexture — под разрешение ролика.
        int width = Mathf.Max(16, Mathf.ClosestPowerOfTwo((int)clip.width));
        int height = Mathf.Max(16, Mathf.ClosestPowerOfTwo((int)clip.height));

        if (currentRt != null)
        {
            if (currentRt.width == width && currentRt.height == height)
            {
                videoPlayer.targetTexture = currentRt;
            }
            else
            {
                RenderTexture.ReleaseTemporary(currentRt);
                currentRt = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32);
                videoPlayer.targetTexture = currentRt;
            }
        }
        else
        {
            currentRt = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32);
            videoPlayer.targetTexture = currentRt;
        }

        rawImage.texture = currentRt;
        videoPlayer.Prepare();
        videoPlayer.Play();
        return currentRt;
    }

    IEnumerator WaitForClipEnd(VideoPlayer videoPlayer)
    {
        // Ждём подготовки и старта.
        while (!videoPlayer.isPlaying)
        {
            if (allowSkipWithSpace && SkipPressed()) yield break;
            yield return null;
        }

        bool ended = false;
        VideoPlayer.EventHandler handler = vp => ended = true;
        videoPlayer.loopPointReached += handler;

        while (!ended)
        {
            if (allowSkipWithSpace && SkipPressed()) break;
            if (!videoPlayer.isPlaying && videoPlayer.isPrepared) ended = true;
            yield return null;
        }

        videoPlayer.loopPointReached -= handler;
        videoPlayer.Stop();
    }

    bool SkipPressed()
    {
        return Input.GetKeyDown(KeyCode.Space);
    }

    static void StretchToParent(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }
}
