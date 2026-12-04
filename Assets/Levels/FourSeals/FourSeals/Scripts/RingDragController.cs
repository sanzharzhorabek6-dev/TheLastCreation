using UnityEngine;

namespace FourSeals
{
    /// <summary>
    /// Ввод мыши: выбирает кольцо по расстоянию от центра механизма и вращает его по углу курсора.
    /// Луч от камеры пересекается с плоскостью механизма (работает и в Perspective, и в Orthographic).
    /// </summary>
    public class RingDragController : MonoBehaviour
    {
        public Camera cam;
        public Transform mechanismRoot;
        public RuneRing[] rings;

        [Tooltip("Допуск по радиусу, чтобы попадать в щели между кольцами.")]
        public float radiusTolerance = 0.025f;
        [Tooltip("Если курсор ближе к центру - угол не обновляется (чтобы не было скачков).")]
        public float minDragRadius = 0.15f;

        bool interactionEnabled = true;
        RuneRing hovered;
        RuneRing active;
        float lastAngle;

        public bool IsDragging { get { return active != null; } }

        void OnDisable()
        {
            if (active != null) active.CancelInteraction();
            active = null;
            if (hovered != null) hovered.SetHighlighted(false);
            hovered = null;
            interactionEnabled = true;
        }

        public void SetInteractionEnabled(bool value)
        {
            interactionEnabled = value;
            if (!value) { ReleaseActive(); SetHover(null); }
        }

        void Update()
        {
            if (cam == null) cam = Camera.main;
            if (cam == null || mechanismRoot == null || rings == null) return;

            if (!interactionEnabled || ClueUI.IsAnyOpen)
            {
                ReleaseActive();
                SetHover(null);
                return;
            }

            Vector2 local;
            bool hasPoint = TryGetLocalPoint(SealInput.MousePosition, out local);

            if (active == null)
            {
                RuneRing target = null;
                if (hasPoint && !SealInput.IsPointerOverUI()) target = FindRing(local);
                SetHover(target);

                if (target != null && SealInput.LeftDown)
                {
                    active = target;                 // только одно кольцо за раз
                    lastAngle = AngleOf(local);
                    active.BeginDrag();
                }
            }
            else
            {
                SetHover(active);
                if (SealInput.LeftHeld)
                {
                    if (hasPoint && local.magnitude >= minDragRadius)
                    {
                        float a = AngleOf(local);
                        active.DragBy(Mathf.DeltaAngle(lastAngle, a));   // корректно проходит границу -180/+180
                        lastAngle = a;
                    }
                }
                else
                {
                    ReleaseActive();
                }
            }
        }

        bool TryGetLocalPoint(Vector2 screenPos, out Vector2 local)
        {
            local = Vector2.zero;
            Ray ray = cam.ScreenPointToRay(screenPos);
            Plane plane = new Plane(mechanismRoot.forward, mechanismRoot.position);
            float enter;
            if (!plane.Raycast(ray, out enter)) return false;
            Vector3 world = ray.GetPoint(enter);
            Vector3 l = mechanismRoot.InverseTransformPoint(world);
            local = new Vector2(l.x, l.y);
            return true;
        }

        static float AngleOf(Vector2 p) { return Mathf.Atan2(p.y, p.x) * Mathf.Rad2Deg; }

        RuneRing FindRing(Vector2 local)
        {
            float r = local.magnitude;
            RuneRing best = null;
            float bestDist = float.MaxValue;
            foreach (var ring in rings)
            {
                if (ring == null) continue;
                if (r < ring.innerRadius - radiusTolerance || r > ring.outerRadius + radiusTolerance) continue;
                float d = Mathf.Abs(r - (ring.innerRadius + ring.outerRadius) * 0.5f);
                if (d < bestDist) { bestDist = d; best = ring; }
            }
            return best;
        }

        void ReleaseActive()
        {
            if (active != null) { active.EndDragAndSnap(); active = null; }
        }

        void SetHover(RuneRing ring)
        {
            if (hovered == ring) return;
            if (hovered != null) hovered.SetHighlighted(false);
            hovered = ring;
            if (hovered != null) hovered.SetHighlighted(true);
        }
    }
}
