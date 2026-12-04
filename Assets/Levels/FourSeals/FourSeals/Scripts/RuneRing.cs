using System;
using System.Collections;
using UnityEngine;

namespace FourSeals
{
    /// <summary>
    /// Одно кольцо. Висит на объекте-пивоте (центр кольца в (0,0)), вращается вокруг локальной оси Z.
    /// Правило: слот i руны стоит на угле 90 + 45*i градусов (против часовой от оси X).
    /// Маркер находится на 90 градусах (сверху). После поворота кольца на step*45 под маркером слот = (-step) mod 8.
    /// </summary>
    public class RuneRing : MonoBehaviour
    {
        public const int SlotCount = 8;
        public const float StepAngle = 45f;

        [Header("Геометрия (локальные единицы механизма)")]
        public float innerRadius = 1f;
        public float outerRadius = 1.5f;

        [Header("Ссылки")]
        public Renderer bodyRenderer;
        public SpriteRenderer[] runeRenderers = new SpriteRenderer[SlotCount];

        [Header("Цвета")]
        public Color bodyNormal = new Color(0.30f, 0.29f, 0.32f);
        public Color bodyHighlight = new Color(0.46f, 0.40f, 0.28f);
        public Color runeNormal = new Color(0.82f, 0.78f, 0.66f);
        public Color runeHighlight = new Color(1f, 0.92f, 0.65f);
        public Color runeActive = new Color(1f, 0.72f, 0.18f);

        [Header("Анимация")]
        public float snapDuration = 0.18f;

        readonly RuneId[] runes = new RuneId[SlotCount];
        float angle;                 // непрерывный угол кольца в градусах
        Material bodyMat;
        bool highlighted;
        bool activated;
        Coroutine snapRoutine;

        public bool IsDragging { get; private set; }
        public bool IsAnimating { get; private set; }
        public float Angle { get { return angle; } }
        public int CurrentStep { get { return Mod(Mathf.RoundToInt(angle / StepAngle), SlotCount); } }
        public int SelectedSlot { get { return Mod(-CurrentStep, SlotCount); } }
        public RuneId SelectedRune { get { return runes[SelectedSlot]; } }
        public RuneId GetRune(int slot) { return runes[slot]; }

        public event Action<RuneRing> Snapped;

        public static int Mod(int a, int m) { return ((a % m) + m) % m; }

        /// <summary>Только расставляет спрайты (безопасно вызывать в редакторе).</summary>
        public void ApplyRuneSprites(RingLayout layout, RuneLibrary library)
        {
            for (int i = 0; i < SlotCount; i++)
            {
                runes[i] = layout.runes[i];
                if (library != null && runeRenderers != null && i < runeRenderers.Length && runeRenderers[i] != null)
                    runeRenderers[i].sprite = library.Get(runes[i]);
            }
        }

        public void Initialize(RingLayout layout, RuneLibrary library)
        {
            ApplyRuneSprites(layout, library);
            angle = layout.startStep * StepAngle;
            activated = false;
            IsDragging = false;
            IsAnimating = false;
            Apply();
            ApplyColors();
        }

        public void BeginDrag()
        {
            if (snapRoutine != null) { StopCoroutine(snapRoutine); snapRoutine = null; }
            IsAnimating = false;
            IsDragging = true;
        }

        public void DragBy(float deltaDegrees)
        {
            if (!IsDragging) return;
            angle += deltaDegrees;
            Apply();
        }

        public void EndDragAndSnap()
        {
            if (!IsDragging) return;
            IsDragging = false;
            snapRoutine = StartCoroutine(SnapRoutine());
        }

        /// <summary>Мгновенно завершает перетаскивание без корутины (например, при закрытии мини-игры).</summary>
        public void CancelInteraction()
        {
            if (snapRoutine != null) { StopCoroutine(snapRoutine); snapRoutine = null; }
            if (!IsDragging) { IsAnimating = false; return; }
            IsDragging = false;
            IsAnimating = false;
            angle = Mod(Mathf.RoundToInt(angle / StepAngle), SlotCount) * StepAngle;
            Apply();
        }

        IEnumerator SnapRoutine()
        {
            IsAnimating = true;
            float from = angle;
            float to = Mathf.Round(angle / StepAngle) * StepAngle;
            float t = 0f;
            while (t < snapDuration)
            {
                t += Time.deltaTime;
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / snapDuration));
                angle = Mathf.Lerp(from, to, k);
                Apply();
                yield return null;
            }
            // фиксируем точное значение и нормализуем в 0..315
            angle = Mod(Mathf.RoundToInt(to / StepAngle), SlotCount) * StepAngle;
            Apply();
            IsAnimating = false;
            snapRoutine = null;
            if (Snapped != null) Snapped(this);
        }

        void Apply()
        {
            transform.localRotation = Quaternion.Euler(0f, 0f, angle);
        }

        public void SetHighlighted(bool value)
        {
            if (highlighted == value) return;
            highlighted = value;
            ApplyColors();
        }

        public void ActivateSelectedRune()
        {
            activated = true;
            var sr = runeRenderers[SelectedSlot];
            if (sr != null) sr.transform.localScale *= 1.25f;
            ApplyColors();
        }

        void ApplyColors()
        {
            if (bodyMat == null && bodyRenderer != null && Application.isPlaying) bodyMat = bodyRenderer.material;
            if (bodyMat != null) bodyMat.color = highlighted ? bodyHighlight : bodyNormal;
            for (int i = 0; i < runeRenderers.Length; i++)
            {
                if (runeRenderers[i] == null) continue;
                Color c = highlighted ? runeHighlight : runeNormal;
                if (activated && i == SelectedSlot) c = runeActive;
                runeRenderers[i].color = c;
            }
        }
    }
}
