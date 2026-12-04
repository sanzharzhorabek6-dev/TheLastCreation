using UnityEngine;
using UnityEngine.UI;

namespace FourSeals
{
    /// <summary>Панель с текстом подсказки (на русском) и иллюстрациями рун.</summary>
    public class ClueUI : MonoBehaviour
    {
        public static ClueUI Instance { get; private set; }
        public static bool IsAnyOpen { get { return Instance != null && Instance.panel != null && Instance.panel.activeSelf; } }
        /// <summary>Кадр, в котором ESC закрыл панель подсказки (чтобы мини-игра не закрылась тем же нажатием).</summary>
        public static int LastEscapeHandledFrame { get; private set; } = -1;

        public GameObject panel;
        public Text titleText;
        public Text bodyText;
        public RectTransform iconsContainer;
        public Button closeButton;

        void Awake()
        {
            Instance = this;
            if (closeButton != null) closeButton.onClick.AddListener(Hide);
            if (panel != null) panel.SetActive(false);
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        void Update()
        {
            if (IsAnyOpen && SealInput.EscapeDown)
            {
                LastEscapeHandledFrame = Time.frameCount;
                Hide();
            }
        }

        public void Show(string title, string body, RuneId[] icons, RuneLibrary library)
        {
            for (int i = iconsContainer.childCount - 1; i >= 0; i--)
                Destroy(iconsContainer.GetChild(i).gameObject);

            titleText.text = title;
            bodyText.text = body;
            if (icons != null)
                foreach (var id in icons) BuildCell(id, library);
            panel.SetActive(true);
        }

        public void Hide() { if (panel != null) panel.SetActive(false); }

        void BuildCell(RuneId id, RuneLibrary library)
        {
            GameObject cell = new GameObject("Cell", typeof(RectTransform));
            cell.transform.SetParent(iconsContainer, false);

            GameObject iconGo = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            iconGo.transform.SetParent(cell.transform, false);
            RectTransform irt = iconGo.GetComponent<RectTransform>();
            irt.anchorMin = irt.anchorMax = new Vector2(0.5f, 1f);
            irt.pivot = new Vector2(0.5f, 1f);
            irt.anchoredPosition = Vector2.zero;
            irt.sizeDelta = new Vector2(100f, 100f);
            Image img = iconGo.GetComponent<Image>();
            img.sprite = library != null ? library.Get(id) : null;
            img.preserveAspect = true;
            img.raycastTarget = false;

            GameObject nameGo = new GameObject("Name", typeof(RectTransform), typeof(Text));
            nameGo.transform.SetParent(cell.transform, false);
            RectTransform nrt = nameGo.GetComponent<RectTransform>();
            nrt.anchorMin = nrt.anchorMax = new Vector2(0.5f, 0f);
            nrt.pivot = new Vector2(0.5f, 0f);
            nrt.anchoredPosition = Vector2.zero;
            nrt.sizeDelta = new Vector2(200f, 40f);
            Text t = nameGo.GetComponent<Text>();
            t.font = bodyText.font;
            t.text = RuneNames.Ru(id);
            t.fontSize = 28;
            t.alignment = TextAnchor.MiddleCenter;
            t.color = new Color(0.92f, 0.86f, 0.70f);
            t.raycastTarget = false;
        }
    }
}
