using System;
using System.Collections;
using UnityEngine;

namespace FourSeals
{
    /// <summary>Состояние головоломки и проверка ответа. Дверь и UI подключаются к нему через событие Solved.</summary>
    public class PuzzleManager : MonoBehaviour
    {
        public PuzzleConfig config;
        public RuneLibrary library;
        [Tooltip("Порядок: внешнее, второе, третье, внутреннее.")]
        public RuneRing[] rings;
        public RingDragController drag;
        public Transform mechanismRoot;
        public AudioSource audioSource;
        public float sinkDistance = 0.12f;

        public event Action Solved;
        public bool IsSolved { get; private set; }

        [Tooltip("Ответ для ЭТОЙ двери (внешнее, второе, третье, внутреннее кольцо). Если длина != 4 — используется ответ из PuzzleConfig.")]
        public RuneId[] solutionOverride;

        bool busy;

        void Awake()
        {
            string error;
            if (config == null) { Debug.LogError("PuzzleManager: не назначен PuzzleConfig."); return; }
            if (!config.Validate(out error)) { Debug.LogError(error); return; }
            for (int i = 0; i < rings.Length; i++) rings[i].Initialize(config.rings[i], library);
        }

        void OnDisable()
        {
            // Мини-игру могли закрыть посреди анимации — не оставляем её в «занятом» состоянии.
            busy = false;
        }

        /// <summary>Вызывается кнопкой "ПРОВЕРИТЬ". Проверяет все 4 кольца одновременно.</summary>
        public void OnCheckPressed()
        {
            if (IsSolved || busy || config == null) return;
            if (drag != null && drag.IsDragging) return;
            foreach (var r in rings) if (r.IsAnimating) return;

            RuneId[] solution = (solutionOverride != null && solutionOverride.Length == rings.Length)
                ? solutionOverride : config.solution;

            bool ok = solution.Length == rings.Length;
            for (int i = 0; ok && i < rings.Length; i++)
                if (rings[i].SelectedRune != solution[i]) ok = false;

            if (ok) StartCoroutine(SuccessRoutine());
            else StartCoroutine(FailRoutine());
        }

        IEnumerator SuccessRoutine()
        {
            IsSolved = true;      // сразу, чтобы нельзя было завершить дважды
            busy = true;
            if (drag != null) drag.SetInteractionEnabled(false);
            foreach (var r in rings) r.ActivateSelectedRune();
            Play(SealAudio.Success);

            Vector3 start = mechanismRoot.localPosition;
            Vector3 end = start + new Vector3(0f, 0f, sinkDistance);
            float t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime;
                mechanismRoot.localPosition = Vector3.Lerp(start, end, Mathf.SmoothStep(0f, 1f, t));
                yield return null;
            }
            mechanismRoot.localPosition = end;
            yield return new WaitForSeconds(0.3f);
            if (Solved != null) Solved();
        }

        IEnumerator FailRoutine()
        {
            busy = true;
            Play(SealAudio.Fail);
            Vector3 basePos = mechanismRoot.localPosition;
            const float duration = 0.35f;
            float t = 0f;
            while (t < duration)
            {
                t += Time.deltaTime;
                float k = 1f - Mathf.Clamp01(t / duration);
                mechanismRoot.localPosition = basePos + new Vector3(Mathf.Sin(t * 70f) * 0.04f * k, 0f, 0f);
                yield return null;
            }
            mechanismRoot.localPosition = basePos;
            busy = false;
        }

        void Play(AudioClip clip)
        {
            if (audioSource != null && clip != null) audioSource.PlayOneShot(clip);
        }

        [ContextMenu("Debug: показать выбранные руны")]
        void DebugLogSelection()
        {
            for (int i = 0; i < rings.Length; i++)
                Debug.Log("Кольцо " + (i + 1) + ": " + rings[i].SelectedRune + " (шаг " + rings[i].CurrentStep + ")");
        }
    }
}
