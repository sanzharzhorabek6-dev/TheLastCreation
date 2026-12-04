using System.Collections;
using UnityEngine;
using UnityEngine.Events;

namespace FourSeals
{
    /// <summary>Открывает дверь, когда головоломка решена. Анимация-заглушка: дверь уезжает вверх. Настраивается в Inspector.</summary>
    public class DoorController : MonoBehaviour
    {
        public PuzzleManager puzzle;
        public Transform doorTransform;
        public Vector3 openOffset = new Vector3(0f, 4.8f, 0f);
        public float duration = 2.5f;
        public AnimationCurve curve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
        public UnityEvent onOpened;

        bool opened;

        void OnEnable() { if (puzzle != null) puzzle.Solved += Open; }
        void OnDisable() { if (puzzle != null) puzzle.Solved -= Open; }

        [ContextMenu("Тест: открыть дверь")]
        public void Open()
        {
            if (opened) return;
            opened = true;
            StartCoroutine(OpenRoutine());
        }

        IEnumerator OpenRoutine()
        {
            Transform d = doorTransform != null ? doorTransform : transform;
            Vector3 start = d.localPosition;
            Vector3 end = start + openOffset;
            float t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime / Mathf.Max(0.01f, duration);
                d.localPosition = Vector3.Lerp(start, end, curve.Evaluate(Mathf.Clamp01(t)));
                yield return null;
            }
            d.localPosition = end;
            if (onOpened != null) onOpened.Invoke();
        }
    }
}
