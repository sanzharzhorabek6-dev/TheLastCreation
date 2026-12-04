using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public sealed class MenuButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
{
    public RectTransform visual;
    public Image background;
    public Image hoverGlow;   // янтарное свечение изнутри (ButtonHoverGlow.png), проявляется при наведении.
    public Image accent;
    public Text label;
    public CanvasGroup group;

    // Палитра Dark Fantasy: обсидиан, состаренное золото, пергамент, приглушённый багрянец.
    public Color idleColor = new Color(1f, 1f, 1f, 0.94f);
    public Color hoverColor = new Color(1f, 0.96f, 0.86f, 1f);
    public Color idleText = new Color(0.918f, 0.886f, 0.827f, 0.95f); // пергамент #EAE2D3
    public Color hoverText = new Color(0.898f, 0.773f, 0.522f);       // яркое золото #E5C585
    public Color accentIdle = new Color(0.431f, 0.149f, 0.169f, 0.9f); // тёмно-багровый #6E262B
    public Color glowColor = new Color(0.898f, 0.773f, 0.522f);        // янтарное свечение
    [Range(0f, 1f)] public float glowAlpha = 0.85f;
    public float hoverShift = 7f;   // лёгкий сдвиг вправо при наведении, px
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
        if (hoverGlow != null)
        {
            var glow = new Color(glowColor.r, glowColor.g, glowColor.b, glowAlpha);
            hoverGlow.color = Color.Lerp(Color.clear, glow, hover);
        }
        if (label != null) label.color = Color.Lerp(idleText, hoverText, hover);
        if (accent != null)
        {
            // Багровый акцент «наливается» золотом при наведении.
            var lit = new Color(hoverText.r, hoverText.g, hoverText.b, 1f);
            accent.color = Color.Lerp(accentIdle, lit, hover);
        }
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
