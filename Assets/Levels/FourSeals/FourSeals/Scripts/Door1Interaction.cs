using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Video;

namespace FourSeals
{
    /// <summary>
    /// Дверь с мини-игрой "Четыре печати". Вешается напрямую на 3D-модель створки двери
    /// (рамка двери может стоять на сцене отдельно как статичный объект).
    /// Показывает подсказку при подходе, по E открывает мини-игру, после победы
    /// плавно открывает створку (Slide или Rotate) и, если указана сцена, загружает её.
    /// </summary>
    public class Door1Interaction : MonoBehaviour
    {
        public enum DoorOpenMode { Slide, Rotate }

        [Header("Ссылки")]
        [Tooltip("Трансформ игрока (если пусто — ищется по тегу Player).")]
        public Transform playerTransform;
        [Tooltip("Менеджер головоломки внутри мини-игры.")]
        public PuzzleManager puzzleManager;
        [Tooltip("Корневой объект мини-игры (камера, механизм, UI). Выключен в покое.")]
        public GameObject minigameRoot;
        [Tooltip("Transform самой двери (если пусто — transform этого объекта).")]
        public Transform doorTransform;

        [Header("Настройки взаимодействия")]
        [Tooltip("Дистанция (по горизонтали) до двери, при которой показывается подсказка.")]
        public float interactionDistance = 3f;
        [Tooltip("Текст подсказки.")]
        public string promptText = "Press E to interact";

        [Header("Правильный ответ")]
        [Tooltip("Правильные руны для ЭТОЙ двери, 4 штуки: внешнее, второе, третье, внутреннее кольцо. " +
                 "Пусто или не 4 элемента — берётся ответ по умолчанию из PuzzleConfig. " +
                 "Значения рун: 0=Sun(Солнце), 1=Moon(Луна), 2=Star(Звезда), 3=Mountain(Гора), 4=River(Река), 5=Eye(Око), 6=Tree(Древо), 7=Gate(Врата).")]
        public RuneId[] correctRunes;

        [Header("Открытие двери")]
        [Tooltip("Slide — сдвиг створки, Rotate — поворот на петлях.")]
        public DoorOpenMode openMode = DoorOpenMode.Slide;
        [Tooltip("Сдвиг створки в ЛОКАЛЬНЫХ координатах (режим Slide): (0, 3.2, 0) вверх или (2.5, 0, 0) вбок.")]
        public Vector3 openOffset = new Vector3(0f, 3.2f, 0f);
        [Tooltip("Поворот створки в градусах (режим Rotate), например (0, 90, 0).")]
        public Vector3 openRotationOffset = new Vector3(0f, 90f, 0f);
        [Tooltip("Скорость открытия (условные единицы в секунду).")]
        public float openSpeed = 2f;
        [Tooltip("Пауза с сообщением об успехе перед закрытием мини-игры.")]
        public float successPause = 1.8f;

        [Header("Переход на сцену (необязательно)")]
        [Tooltip("Имя сцены для загрузки после решения. Если пусто — дверь просто открывается без смены сцены.")]
        public string targetSceneName = "";
        [Tooltip("Задержка после открытия двери перед загрузкой сцены, сек.")]
        public float sceneLoadDelay = 0.5f;
        [Tooltip("Разблокировать следующий уровень в главном меню при переходе.")]
        public bool unlockLevelInMenu = true;
        [Tooltip("Какой уровень разблокировать при переходе.")]
        public int unlockedLevelNumber = 2;

        [Header("Видеокатсцена (необязательно)")]
        [Tooltip("Видео, которое играет после решения головоломки, перед загрузкой сцены. Если пусто — видео нет.")]
        public VideoClip cutsceneVideoClip;
        [Tooltip("Пропуск видео клавишей Space.")]
        public bool allowSkipWithSpace = true;

        static readonly string SuccessMessage = "ПЕЧАТИ ПРОБУЖИЛИСЬ — ПУТЬ ОТКРЫТ";
        static readonly string SolvedNotice = "Печати пробудились. Путь открыт.";

        bool isNear;
        bool minigameOpen;
        bool unlocked;
        bool doorOpening;
        bool showSuccess;

        /// <summary>Открыта ли мини-игра какой-либо двери. HUD по этому флагу не открывает справочник по ESC.</summary>
        public static bool AnyMinigameOpen { get; private set; }

        /// <summary>Кадр, в котором ESC закрыл мини-игру двери (чтобы другие UI не отработали то же нажатие).</summary>
        public static int LastEscapeHandledFrame { get; private set; } = -1;

        void Awake()
        {
            if (playerTransform == null)
            {
                GameObject player = GameObject.FindWithTag("Player");
                if (player != null) playerTransform = player.transform;
            }

            // Створка по умолчанию — сам объект, на котором висит скрипт.
            if (doorTransform == null) doorTransform = transform;

            if (puzzleManager != null) puzzleManager.Solved += OnPuzzleSolved;

            // Мини-игра спрятана до первого взаимодействия.
            if (minigameRoot != null) minigameRoot.SetActive(false);
        }

        void OnDestroy()
        {
            if (puzzleManager != null) puzzleManager.Solved -= OnPuzzleSolved;
            if (minigameOpen)
            {
                AnyMinigameOpen = false;
                ReleaseGameplay();
            }
        }

        void Update()
        {
            if (unlocked || playerTransform == null) return;

            if (minigameOpen)
            {
                if (SealInput.EscapeDown &&
                    !ClueUI.IsAnyOpen &&
                    ClueUI.LastEscapeHandledFrame != Time.frameCount)
                {
                    // Помечаем кадр: ESC уже закрыл мини-игру — справочник HUD
                    // не должен открываться тем же нажатием (иначе игра зависает на паузе).
                    LastEscapeHandledFrame = Time.frameCount;
                    CloseMinigame();
                }
                return;
            }

            // Не открываем мини-игру поверх другого полноэкранного UI (диалог и т.п.).
            if (PlayerController.InputLocked) { isNear = false; return; }

            Vector3 a = transform.position;
            Vector3 b = playerTransform.position;
            a.y = 0f;
            b.y = 0f;
            isNear = (a - b).sqrMagnitude <= interactionDistance * interactionDistance;

            if (isNear && Input.GetKeyDown(KeyCode.E)) OpenMinigame();
        }

        void OpenMinigame()
        {
            if (minigameOpen || unlocked) return;
            minigameOpen = true;
            AnyMinigameOpen = true;

            if (minigameRoot != null) minigameRoot.SetActive(true);

            if (puzzleManager != null)
            {
                // Страховка: если кольца ни разу не инициализировались (Awake мини-игры
                // мог не выполниться), делаем это при открытии — иначе SelectedRune
                // всегда возвращает Sun и правильная комбинация не проходит проверку.
                puzzleManager.EnsureInitialized();

                // Ответ для этой двери: из Inspector (если задан) или из PuzzleConfig по умолчанию.
                puzzleManager.solutionOverride =
                    (correctRunes != null && correctRunes.Length == 4) ? correctRunes : null;

                if (puzzleManager.drag != null)
                    puzzleManager.drag.SetInteractionEnabled(true);
            }

            PlayerController.InputLocked = true;
            PlayerHealth.HudHidden = true;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        /// <param name="keepLocked">
        /// true — игрок остаётся «замороженным» (выход после ПОБЕДЫ: дальше открывается
        /// дверь и загружается сцена, управление возвращать не нужно).
        /// false — обычный выход по ESC, управление возвращается игроку.
        /// </param>
        void CloseMinigame(bool keepLocked = false)
        {
            if (!minigameOpen) return;
            minigameOpen = false;
            AnyMinigameOpen = false;

            if (minigameRoot != null) minigameRoot.SetActive(false);

            if (keepLocked)
            {
                // HUD возвращаем, но ввод остаётся заблокированным до конца перехода.
                PlayerHealth.HudHidden = false;
            }
            else
            {
                ReleaseGameplay();
            }
        }

        void ReleaseGameplay()
        {
            PlayerController.InputLocked = false;
            PlayerHealth.HudHidden = false;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        void OnPuzzleSolved()
        {
            if (unlocked) return;
            unlocked = true;   // повторная активация запрещена сразу
            isNear = false;
            StartCoroutine(SuccessRoutine());
        }

        IEnumerator SuccessRoutine()
        {
            showSuccess = true;

            // Даём доиграть короткой анимации успеха внутри мини-игры.
            float t = 0f;
            while (t < successPause)
            {
                t += Time.unscaledDeltaTime;
                yield return null;
            }

            // Выход после ПОБЕДЫ: игрок остаётся «замороженным», пока открывается
            // дверь / играет катсцена / грузится сцена (см. CloseMinigame(keepLocked)).
            CloseMinigame(keepLocked: true);
            showSuccess = false;

            if (PlayerHealth.Current != null) PlayerHealth.Current.Notice(SolvedNotice);

            // Плавно открываем створку в любом случае.
            yield return OpenDoorRoutine();

            // Если указано видео — видеокатсцена между решением и загрузкой сцены.
            if (cutsceneVideoClip != null)
                yield return PlayCutsceneRoutine();

            // Если указано имя сцены — после открытия двери загружаем её.
            if (!string.IsNullOrWhiteSpace(targetSceneName))
            {
                if (!Application.CanStreamedLevelBeLoaded(targetSceneName))
                {
                    Debug.LogWarning("[Door1Interaction] Сцена '" + targetSceneName +
                        "' не добавлена в Build Settings. Дверь открыта, перехода нет.");
                    if (PlayerHealth.Current != null)
                        PlayerHealth.Current.Notice("Дверь заперта... (сцена не добавлена в Build Settings)");
                    // Перехода не будет — отпускаем игрока.
                    ReleaseGameplay();
                    yield break;
                }

                float delay = 0f;
                while (delay < sceneLoadDelay)
                {
                    delay += Time.unscaledDeltaTime;
                    yield return null;
                }

                if (unlockLevelInMenu && MainMenuSettings.UnlockedLevel < unlockedLevelNumber)
                {
                    PlayerPrefs.SetInt(MainMenuSettings.UnlockedLevelKey, unlockedLevelNumber);
                    PlayerPrefs.Save();
                }

                Debug.Log("[Door1Interaction] Загрузка сцены: " + targetSceneName);
                // InputLocked остаётся true: новая сцена сама сбросит его в PlayerController.Awake.
                SceneManager.LoadScene(targetSceneName);
            }
            else
            {
                // Сцены нет — дверь открыта, возвращаем управление игроку.
                ReleaseGameplay();
            }
        }

        /// <summary>
        /// Полноэкранная видеокатсцена на Overlay Canvas с чёрным фоном.
        /// </summary>
        IEnumerator PlayCutsceneRoutine()
        {
            // Блокируем управление и гасим посторонние звуки.
            PlayerController.InputLocked = true;
            AudioListener.pause = true;

            // --- Экранный Overlay Canvas с чёрным фоном ---
            var canvasGo = new GameObject("CutsceneCanvas");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 1000;

            var bgGo = new GameObject("BlackBackground", typeof(Image));
            bgGo.transform.SetParent(canvasGo.transform, false);
            bgGo.GetComponent<Image>().color = Color.black;
            StretchToParent(bgGo.GetComponent<RectTransform>());

            var videoGo = new GameObject("CutsceneImage", typeof(RawImage));
            videoGo.transform.SetParent(canvasGo.transform, false);
            var rawImage = videoGo.GetComponent<RawImage>();
            StretchToParent(videoGo.GetComponent<RectTransform>());

            // --- VideoPlayer + AudioSource (звук играет поверх AudioListener.pause) ---
            var audioGo = new GameObject("CutsceneAudioSource");
            var audioSource = audioGo.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.ignoreListenerPause = true;

            var videoPlayer = audioGo.AddComponent<VideoPlayer>();
            videoPlayer.playOnAwake = false;
            videoPlayer.waitForFirstFrame = true;
            videoPlayer.source = VideoSource.VideoClip;
            videoPlayer.clip = cutsceneVideoClip;
            videoPlayer.audioOutputMode = VideoAudioOutputMode.AudioSource;
            videoPlayer.SetTargetAudioSource(0, audioSource);
            videoPlayer.renderMode = VideoRenderMode.RenderTexture;

            // RenderTexture под разрешение ролика.
            int width = Mathf.Max(16, Mathf.ClosestPowerOfTwo((int)cutsceneVideoClip.width));
            int height = Mathf.Max(16, Mathf.ClosestPowerOfTwo((int)cutsceneVideoClip.height));
            var rt = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32);
            videoPlayer.targetTexture = rt;
            rawImage.texture = rt;

            bool ended = false;
            VideoPlayer.EventHandler handler = vp => ended = true;
            videoPlayer.loopPointReached += handler;

            videoPlayer.Prepare();

            // Ждём подготовки ролика (можно пропустить по Space, если разрешено).
            while (!videoPlayer.isPrepared)
            {
                if (allowSkipWithSpace && Input.GetKeyDown(KeyCode.Space)) { ended = true; break; }
                yield return null;
            }

            if (!ended)
            {
                videoPlayer.Play();

                // Ждём фактического старта воспроизведения.
                while (!videoPlayer.isPlaying)
                {
                    if (allowSkipWithSpace && Input.GetKeyDown(KeyCode.Space)) { ended = true; break; }
                    yield return null;
                }

                // Конец ролика — ТОЛЬКО по событию loopPointReached (или пропуск по Space).
                while (!ended)
                {
                    if (allowSkipWithSpace && Input.GetKeyDown(KeyCode.Space)) break;
                    yield return null;
                }
            }

            videoPlayer.loopPointReached -= handler;
            videoPlayer.Stop();

            RenderTexture.ReleaseTemporary(rt);
            Destroy(audioGo);
            Destroy(canvasGo);

            // ВАЖНО: InputLocked остаётся true — игрок «заморожен» до загрузки сцены
            // (новая сцена сама сбросит его в PlayerController.Awake; если сцены нет,
            // его отпустит SuccessRoutine). Раньше сброс здесь размораживал игрока
            // посреди перехода.
            PlayerHealth.HudHidden = false;

            // Возвращаем звук.
            AudioListener.pause = false;
        }

        static void StretchToParent(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        IEnumerator OpenDoorRoutine()
        {
            if (doorTransform == null) yield break;
            if (doorOpening) yield break;
            doorOpening = true;

            if (openMode == DoorOpenMode.Slide)
            {
                Vector3 start = doorTransform.localPosition;
                Vector3 end = start + openOffset;
                float t = 0f;
                while (t < 1f)
                {
                    t += Time.deltaTime * openSpeed;
                    float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));
                    doorTransform.localPosition = Vector3.Lerp(start, end, k);
                    yield return null;
                }
                doorTransform.localPosition = end;
            }
            else // Rotate
            {
                Quaternion startRot = doorTransform.localRotation;
                Vector3 startEuler = doorTransform.localEulerAngles;
                Quaternion endRot = Quaternion.Euler(startEuler + openRotationOffset);
                float t = 0f;
                while (t < 1f)
                {
                    t += Time.deltaTime * openSpeed;
                    float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));
                    doorTransform.localRotation = Quaternion.Slerp(startRot, endRot, k);
                    yield return null;
                }
                doorTransform.localRotation = endRot;
            }

            doorOpening = false;
        }

        void OnGUI()
        {
            if (showSuccess)
            {
                var style = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontSize = 40,
                    fontStyle = FontStyle.Bold
                };
                style.normal.textColor = new Color(1f, 0.85f, 0.45f, 1f);
                GUI.Label(new Rect(0f, Screen.height * 0.42f, Screen.width, 60f), SuccessMessage, style);
                return;
            }

            if (!isNear || minigameOpen || unlocked) return;

            var box = new GUIStyle(GUI.skin.box) { alignment = TextAnchor.MiddleCenter, fontSize = 24 };
            var label = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 24 };
            label.normal.textColor = new Color(1f, 0.95f, 0.8f, 1f);
            Rect r = new Rect(Screen.width * 0.5f - 190f, Screen.height * 0.72f, 380f, 52f);
            GUI.Box(r, GUIContent.none, box);
            GUI.Label(r, promptText, label);
        }

        [ContextMenu("Тест: открыть дверь")]
        public void DebugOpenDoor()
        {
            if (!doorOpening) StartCoroutine(OpenDoorRoutine());
        }
    }
}
