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

        int? owner;
        Vector2 origin;
        Vector2 rest;
        float turn;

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

        public void OnInitializePotentialDrag(PointerEventData data) => data.useDragThreshold = false;

        public void OnPointerDown(PointerEventData data)
        {
            if (owner.HasValue || data.button != PointerEventData.InputButton.Left) return;
            owner = data.pointerId;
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
            if (owner == data.pointerId) Release();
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
            Movement = default;
            if (!HasStick) return;
            stick.anchoredPosition = rest;
            handle.anchoredPosition = default;
        }

        void OnDisable()
        {
            Release();
            turn = 0;
        }
    }
}
