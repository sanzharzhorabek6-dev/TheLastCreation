using UnityEngine;

namespace FourSeals
{
    /// <summary>
    /// Физический предмет-подсказка. Нужен Collider. Можно двигать по уровню как угодно.
    /// В прототипе открывается кликом мыши; для своей игры вызывайте Interact() из своего кода (E, луч из глаз и т.д.).
    /// </summary>
    public class ClueInteractable : MonoBehaviour
    {
        public string title = "Подсказка";
        [TextArea(2, 6)] public string body;
        public RuneId[] illustrations;
        public RuneLibrary library;
        public Camera cam;
        public Renderer highlightRenderer;
        public Color normalColor = new Color(0.33f, 0.31f, 0.28f);
        public Color hoverColor = new Color(0.55f, 0.48f, 0.32f);

        Collider col;
        Material mat;
        bool hover;

        void Awake()
        {
            col = GetComponent<Collider>();
            if (highlightRenderer == null) highlightRenderer = GetComponent<Renderer>();
            if (highlightRenderer != null) { mat = highlightRenderer.material; mat.color = normalColor; }
        }

        void Update()
        {
            if (cam == null) cam = Camera.main;
            if (cam == null || col == null) return;

            bool over = false;
            if (!ClueUI.IsAnyOpen && !SealInput.IsPointerOverUI())
            {
                Ray ray = cam.ScreenPointToRay(SealInput.MousePosition);
                RaycastHit hit;
                over = Physics.Raycast(ray, out hit, 100f) && hit.collider == col;
            }
            SetHover(over);
            if (over && SealInput.LeftDown) Interact();
        }

        public void Interact()
        {
            if (ClueUI.Instance != null) ClueUI.Instance.Show(title, body, illustrations, library);
        }

        void SetHover(bool value)
        {
            if (hover == value) return;
            hover = value;
            if (mat != null) mat.color = hover ? hoverColor : normalColor;
        }
    }
}
