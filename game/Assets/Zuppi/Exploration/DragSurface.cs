using UnityEngine;
using UnityEngine.EventSystems;

namespace Zuppi.Exploration
{
    // One pointer owns this surface until release, even when it crosses the screen.
    public sealed class DragSurface : MonoBehaviour, IPointerDownHandler, IPointerUpHandler,
        IInitializePotentialDragHandler, IDragHandler
    {
        [SerializeField] RectTransform stick;
        [SerializeField] RectTransform handle;
        [SerializeField, Min(1)] float radius = 56f;
        [SerializeField, Range(0, 0.5f)] float deadZone = 0.14f;
        // How far a tapping finger may wander, as a part of the screen height. Room for an unsteady hand.
        [SerializeField, Range(0, 0.2f)] float wander = 0.05f;

        int? owner;
        Vector2 origin;
        Vector2 rest;
        float turn;
        bool taps;
        // A finger that may still turn out to be a tap.
        bool undecided;
        bool counts;
        Vector2 pressed;
        Vector2? tap;
        float restsUntil;

        public bool HasStick => stick && handle && radius > 0;
        public bool IsLookSurface => !stick && !handle;
        public Vector2 Movement { get; private set; }

        void Awake()
        {
            if (stick != null) rest = stick.anchoredPosition;
        }

        public void SetLarge(bool large)
        {
            if (HasStick) stick.localScale = Vector3.one * (large ? 1.25f : 1);
        }

        // Reports taps. A drag then starts only once the finger has clearly moved.
        public void SetTaps(bool on)
        {
            if (taps == on) return;
            taps = on;
            tap = null;
        }

        // Where the last tap was released, once. There is no limit on how long it was held.
        public Vector2? ConsumeTap()
        {
            var last = tap;
            tap = null;
            return last;
        }

        // The second half of a double tap on a closing button must not send the explorer away.
        void OnEnable() => restsUntil = Time.unscaledTime + 0.5f;

        public void OnInitializePotentialDrag(PointerEventData data) => data.useDragThreshold = false;

        public void OnPointerDown(PointerEventData data)
        {
            if (owner.HasValue || data.button != PointerEventData.InputButton.Left) return;
            owner = data.pointerId;
            pressed = data.position;
            undecided = taps;
            counts = Time.unscaledTime >= restsUntil;
            if (!undecided) Grab(data);
        }

        void Grab(PointerEventData data)
        {
            undecided = false;
            if (!HasStick) return;

            var area = (RectTransform)transform;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(area, data.position,
                data.pressEventCamera, out origin);
            var extent = stick.rect.size * (0.5f * stick.localScale.x);
            var center = Vector2.Max(area.rect.min + extent, Vector2.Min(area.rect.max - extent, origin));
            stick.localPosition = center;
        }

        public void OnDrag(PointerEventData data)
        {
            if (owner != data.pointerId) return;
            if (undecided)
            {
                if ((data.position - pressed).magnitude > wander * Screen.height) Grab(data);
                return;
            }
            if (IsLookSurface)
            {
                turn += data.delta.x / Mathf.Max(1, Screen.height);
                return;
            }

            RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform,
                data.position, data.pressEventCamera, out var position);
            var offset = Vector2.ClampMagnitude((position - origin) / (radius * stick.localScale.x), 1);
            handle.anchoredPosition = offset * radius;
            Movement = offset.normalized * Mathf.InverseLerp(deadZone, 1, offset.magnitude);
        }

        public void OnPointerUp(PointerEventData data)
        {
            if (owner != data.pointerId) return;
            if (undecided && counts && !TrailButton.Cancelled(data)) tap = data.position;
            Release();
        }

        public float ConsumeTurn()
        {
            var delta = turn;
            turn = 0;
            return delta;
        }

        void Release()
        {
            owner = null;
            undecided = false;
            Movement = default;
            if (!HasStick) return;
            stick.anchoredPosition = rest;
            handle.anchoredPosition = default;
        }

        void OnDisable()
        {
            Release();
            turn = 0;
            tap = null;
        }
    }
}
