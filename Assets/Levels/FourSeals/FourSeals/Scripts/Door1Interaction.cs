using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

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

        static readonly string SuccessMessage = "ПЕЧАТИ ПРОБУЖИЛИСЬ — ПУТЬ ОТКРЫТ";
        static readonly string SolvedNotice = "Печати пробудились. Путь открыт.";

        bool isNear;
        bool minigameOpen;
        bool unlocked;
        bool doorOpening;
        bool showSuccess;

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
            if (minigameOpen) ReleaseGameplay();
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

            if (minigameRoot != null) minigameRoot.SetActive(true);

            if (puzzleManager != null)
            {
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

        void CloseMinigame()
        {
            if (!minigameOpen) return;
            minigameOpen = false;

            if (minigameRoot != null) minigameRoot.SetActive(false);

            ReleaseGameplay();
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

            CloseMinigame();
            showSuccess = false;

            if (PlayerHealth.Current != null) PlayerHealth.Current.Notice(SolvedNotice);

            // Плавно открываем створку в любом случае.
            yield return OpenDoorRoutine();

            // Если указано имя сцены — после открытия двери загружаем её.
            if (!string.IsNullOrWhiteSpace(targetSceneName))
            {
                if (!Application.CanStreamedLevelBeLoaded(targetSceneName))
                {
                    Debug.LogWarning("[Door1Interaction] Сцена '" + targetSceneName +
                        "' не добавлена в Build Settings. Дверь открыта, перехода нет.");
                    if (PlayerHealth.Current != null)
                        PlayerHealth.Current.Notice("Дверь заперта... (сцена не добавлена в Build Settings)");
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
                SceneManager.LoadScene(targetSceneName);
            }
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
