using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public sealed class MenuButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
{
    public RectTransform visual;
    public Image background;
    public Image accent;
    public Text label;
    public CanvasGroup group;

    public Color idleColor = new Color(0.07f, 0.06f, 0.09f, 0.85f);
    public Color hoverColor = new Color(0.28f, 0.19f, 0.09f, 0.95f);
    public Color idleText = new Color(0.78f, 0.74f, 0.66f);
    public Color hoverText = new Color(1f, 0.86f, 0.52f);
    public float hoverShift = 16f;
    public float hoverSpeed = 8f;

    public bool selected;

    bool hovered;
    float hover;
    float introOffset;

    Button clickable;

    // Кнопки внутри неактивных модальных окон не получают Awake, поэтому берём Button лениво.
    public Button Clickable
    {
        get
        {
            if (clickable == null) clickable = GetComponent<Button>();
            return clickable;
        }
    }

    void Update()
    {
        bool active = (hovered || selected) && Clickable.interactable;
        hover = Mathf.MoveTowards(hover, active ? 1f : 0f, hoverSpeed * Time.unscaledDeltaTime);

        if (background != null) background.color = Color.Lerp(idleColor, hoverColor, hover);
        if (label != null) label.color = Color.Lerp(idleText, hoverText, hover);
        if (accent != null) accent.color = new Color(hoverText.r, hoverText.g, hoverText.b, hover);
        if (visual != null) visual.localPosition = new Vector3(hoverShift * hover + introOffset, 0f, 0f);
    }

    public IEnumerator PlayIntro(float delay)
    {
        if (group != null) group.alpha = 0f;
        yield return new WaitForSecondsRealtime(delay);
        float t = 0f;
        while (t < 1f)
        {
            t += Time.unscaledDeltaTime / 0.55f;
            float e = 1f - Mathf.Pow(1f - Mathf.Clamp01(t), 3f);
            if (group != null) group.alpha = e;
            introOffset = Mathf.Lerp(-60f, 0f, e);
            yield return null;
        }
        introOffset = 0f;
        if (group != null) group.alpha = 1f;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        hovered = true;
        if (Clickable.interactable && ProceduralAudio.Instance != null) ProceduralAudio.Instance.PlayHover();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        hovered = false;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (Clickable.interactable && ProceduralAudio.Instance != null) ProceduralAudio.Instance.PlayClick();
    }
}
