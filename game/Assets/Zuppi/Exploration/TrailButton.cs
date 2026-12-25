using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Zuppi.Exploration
{
    // A press belongs to the visible action, even if another one later appears under the finger.
    public sealed class TrailButton : Button
    {
        int? owner;
        float restsUntil;

        public bool Resting => Time.unscaledTime < restsUntil;

        // Ignores presses for longer than the gap in a double tap, so the second tap does not count.
        public void Rest() => restsUntil = Time.unscaledTime + 0.5f;

        public override void OnPointerDown(PointerEventData data)
        {
            if (Resting || owner.HasValue || data.button != PointerEventData.InputButton.Left || !IsInteractable()) return;
            owner = data.pointerId;
            base.OnPointerDown(data);
        }

        public override void OnPointerExit(PointerEventData data)
        {
            if (owner == data.pointerId)
            {
                CancelPress();
                base.OnPointerUp(data);
            }
            base.OnPointerExit(data);
        }

        public override void OnPointerClick(PointerEventData data)
        {
            if (owner != data.pointerId || data.button != PointerEventData.InputButton.Left) return;
            owner = null;
            if (Cancelled(data)) return;
            base.OnPointerClick(data);
        }

        // The UI module also reports a release for a system-cancelled touch.
        internal static bool Cancelled(PointerEventData data) =>
            data is ExtendedPointerEventData pointer && pointer.control?.parent is TouchControl touch &&
            touch.phase.ReadValue() != UnityEngine.InputSystem.TouchPhase.Ended;

        public void CancelPress() => owner = null;

        protected override void OnDisable()
        {
            CancelPress();
            base.OnDisable();
        }
    }
}
