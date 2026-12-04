using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Дверь перехода на следующий уровень. Игрок входит в триггер — плавно появляется
// подсказка в стиле уведомлений главного меню, нажимает E — загружается сцена из инспектора.
// Для работы у объекта двери должен быть Collider с Is Trigger.
// Плашка подсказки строится в рантайме и не требует настройки в инспекторе.
public sealed class LevelDoor : MonoBehaviour
{
    [Header("Куда ведёт дверь (заполните одно из двух):")]
    [SerializeField] private string nextSceneName = "Level_2";
    [SerializeField] private int nextSceneIndex = -1; // -1 = использовать имя сцены

    [Header("Подсказка")]
    [SerializeField] private string hintText = "Нажмите [E], чтобы войти";
    [SerializeField] private bool unlockLevelInMenu = true; // обновить прогресс в главном меню
    [SerializeField] private int unlockedLevelNumber = 2;   // какой уровень разблокировать при переходе

    private bool playerInside;

    private static readonly Color Gold = new Color(0.91f, 0.82f, 0.56f);
    private static DoorHintUI hint;

    private void OnTriggerEnter(Collider other)
    {
        if (other.GetComponent<PlayerHealth>() != null)
        {
            playerInside = true;
            if (hint == null || !hint.IsValid) hint = new DoorHintUI();
            hint.Show(hintText);
            Debug.Log("[LevelDoor] Игрок у двери: " + name);
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.GetComponent<PlayerHealth>() != null)
        {
            playerInside = false;
            if (hint != null) hint.Hide();
        }
    }

    private void Update()
    {
        if (playerInside && !PlayerController.InputLocked && Input.GetKeyDown(KeyCode.E))
        {
            if (hint != null) hint.Hide();
            LoadNextLevel();
        }
    }

    private void OnDisable()
    {
        // Страховка: если дверь внезапно выключили/уничтожили, подсказка не зависнет на экране.
        if (playerInside && hint != null) hint.Hide();
        playerInside = false;
    }

    private void LoadNextLevel()
    {
        bool byIndex = nextSceneIndex >= 0;
        bool canLoad = byIndex
            ? nextSceneIndex < SceneManager.sceneCountInBuildSettings
            : Application.CanStreamedLevelBeLoaded(nextSceneName);

        if (!canLoad)
        {
            string target = byIndex ? "индекс " + nextSceneIndex : "сцена '" + nextSceneName + "'";
            Debug.LogWarning("[LevelDoor] " + target + " не добавлена в Build Settings. Переход отменён.");
            PlayerHealth.Current?.Notice("Дверь заперта... (сцена не добавлена в Build Settings)");
            return;
        }

        if (unlockLevelInMenu && MainMenuSettings.UnlockedLevel < unlockedLevelNumber)
        {
            PlayerPrefs.SetInt(MainMenuSettings.UnlockedLevelKey, unlockedLevelNumber);
            PlayerPrefs.Save();
        }

        Debug.Log("[LevelDoor] Загрузка уровня: " + (byIndex ? "#" + nextSceneIndex : nextSceneName));
        if (byIndex) SceneManager.LoadScene(nextSceneIndex);
        else SceneManager.LoadScene(nextSceneName);
    }

    // Плашка подсказки в точном стиле уведомления главного меню (MainMenuSceneBuilder.UI):
    // полупрозрачная скруглённая плашка 760x64 внизу по центру, золотая рамка-Outline,
    // текст 24px золотом по центру, плавное появление/затухание через CanvasGroup.
    private sealed class DoorHintUI
    {
        readonly CanvasGroup group;
        readonly Text label;
        readonly DoorHintRunner runner;
        Coroutine routine;

        public DoorHintUI()
        {
            var canvasGo = new GameObject("DoorHintCanvas", typeof(Canvas), typeof(DoorHintRunner));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            runner = canvasGo.GetComponent<DoorHintRunner>();
            runner.hideFlags = HideFlags.HideAndDontSave; // сцена не должна ссылаться на объект, DontDestroyOnLoad не нужен

            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            var notif = NewRect("Notification", canvasGo.transform,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 60f), new Vector2(760f, 64f));
            var img = notif.gameObject.AddComponent<Image>();
            img.sprite = ProceduralUIArt.Rounded;
            img.type = Image.Type.Sliced;
            img.color = new Color(0.03f, 0.03f, 0.05f, 0.92f);
            img.raycastTarget = false;

            var outline = notif.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(Gold.r, Gold.g, Gold.b, 0.45f);
            outline.effectDistance = new Vector2(2f, -2f);

            group = notif.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.blocksRaycasts = false;

            var textRt = NewRect("Text", notif, Vector2.zero, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(760f, 64f));
            textRt.anchorMax = Vector2.one;
            label = textRt.gameObject.AddComponent<Text>();
            try { label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); }
            catch (System.Exception) { label.font = Resources.GetBuiltinResource<Font>("Arial.ttf"); }
            label.fontSize = 24;
            label.color = Gold;
            label.alignment = TextAnchor.MiddleCenter;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            label.raycastTarget = false;
        }

        void StartRoutine(IEnumerator routine_)
        {
            if (runner != null)
            {
                if (routine != null) runner.StopCoroutine(routine);
                routine = runner.StartCoroutine(routine_);
            }
        }

        IEnumerator Fade(float duration, float target)
        {
            float from = group.alpha;
            float t = 0f;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                group.alpha = Mathf.Lerp(from, target, t / duration);
                yield return null;
            }
            group.alpha = target;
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

        public bool IsValid => group != null;

        public void Show(string text)
        {
            if (group == null) return;
            label.text = text;
            StartRoutine(Fade(0.2f, 1f));
        }

        public void Hide()
        {
            if (group == null) return;
            StartRoutine(Fade(0.5f, 0f));
        }
    }

    // Крохотный MonoBehaviour, чтобы Canvas подсказки мог запускать корутины затухания.
    private sealed class DoorHintRunner : MonoBehaviour { }
}
