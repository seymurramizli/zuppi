using System;
using UnityEngine;
using UnityEngine.UI;

namespace Zuppi.Exploration
{
    public sealed class ForestFocus : MonoBehaviour
    {
        [Serializable]
        class Landmark
        {
            public BoxCollider bounds;
            public string verb;
            public string title;
            [TextArea] public string message;

            public Vector3 Center => bounds.bounds.center;
            public bool Ready => bounds && !string.IsNullOrWhiteSpace(verb) &&
                !string.IsNullOrWhiteSpace(title) && !string.IsNullOrWhiteSpace(message);
        }

        [SerializeField] Landmark[] landmarks;
        [SerializeField] Transform fern;
        [SerializeField, Min(0.1f)] float fernReach = 2.6f;
        [SerializeField, Min(0.1f)] float reach = 2;
        [SerializeField, Min(0.1f)] float release = 2.5f;
        [SerializeField] RectTransform frame;
        [SerializeField] TrailButton action;
        [SerializeField] Text verb;
        [SerializeField] GameObject note;
        [SerializeField] Text title;
        [SerializeField] Text message;
        [SerializeField] TrailButton back;

        Landmark current;
        Landmark requested;

        public bool Ready => fern && fernReach > 0 && landmarks != null && landmarks.Length > 0 &&
            Array.TrueForAll(landmarks, item => item != null && item.Ready) &&
            reach > 0 && release >= reach && frame && action && verb && note && title && message && back;

        public void Bind(Action close)
        {
            action.onClick.AddListener(Request);
            back.onClick.AddListener(() => close());
            Clear();
        }

        public void ShowNote(bool visible) => note.SetActive(visible);

        public void Clear()
        {
            current = requested = null;
            action.gameObject.SetActive(false);
            frame.gameObject.SetActive(false);
        }

        public void Request() => requested = current;

        // Recheck reach and sight after this frame's movement, before honoring a tap.
        public bool Refresh(Vector3 position, Camera camera, out Vector3? discovery)
        {
            var next = Pick(position, camera);
            discovery = next?.Center ?? NearbyFern(position);
            if (next != current)
            {
                Clear();
                if (next != null)
                {
                    current = next;
                    verb.text = next.verb;
                    action.gameObject.SetActive(true);
                    frame.gameObject.SetActive(true);
                }
            }

            if (current == null) return false;
            FrameTarget(camera, current.bounds);
            if (requested != current) return false;

            title.text = current.title;
            message.text = current.message;
            Clear();
            return true;
        }

        Vector3? NearbyFern(Vector3 position)
        {
            // The clearing has no action or message. Zuppi can still notice it.
            if (!fern.gameObject.activeInHierarchy ||
                (fern.position - position).sqrMagnitude > fernReach * fernReach) return null;
            var eyeLevel = Vector3.up * 0.5f;
            if (Physics.Linecast(position + eyeLevel, fern.position + eyeLevel, Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore)) return null;
            return fern.position;
        }

        Landmark Pick(Vector3 position, Camera camera)
        {
            Landmark nearest = null;
            var nearestSquared = reach * reach;
            foreach (var item in landmarks)
            {
                var box = item.bounds;
                if (!box || !box.enabled || !box.gameObject.activeInHierarchy) continue;
                var center = item.Center;
                var delta = center - position;
                var distanceSquared = delta.x * delta.x + delta.z * delta.z;
                var limitSquared = item == current ? release * release : nearestSquared;
                if (distanceSquared > limitSquared) continue;

                var point = camera.WorldToScreenPoint(center);
                if (point.z <= camera.nearClipPlane ||
                    !RectTransformUtility.RectangleContainsScreenPoint((RectTransform)frame.parent, point)) continue;
                if (Physics.Linecast(camera.transform.position, center, out var hit,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && hit.collider != box) continue;

                if (item == current) return current;
                nearest = item;
                nearestSquared = distanceSquared;
            }
            return nearest;
        }

        void FrameTarget(Camera camera, BoxCollider box)
        {
            // Project the oriented box so the brackets fit even a long, angled stack.
            var parent = (RectTransform)frame.parent;
            var min = Vector2.positiveInfinity;
            var max = Vector2.negativeInfinity;
            var half = box.size * 0.5f;
            for (var i = 0; i < 8; i++)
            {
                var offset = new Vector3((i & 1) == 0 ? -half.x : half.x,
                    (i & 2) == 0 ? -half.y : half.y, (i & 4) == 0 ? -half.z : half.z);
                var world = box.transform.TransformPoint(box.center + offset);
                Vector2 screen = camera.WorldToScreenPoint(world);
                min = Vector2.Min(min, screen);
                max = Vector2.Max(max, screen);
            }

            const float padding = 10;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, min, null, out var lower);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, max, null, out var upper);
            min = Vector2.Max(lower - Vector2.one * padding, parent.rect.min);
            max = Vector2.Min(upper + Vector2.one * padding, parent.rect.max);
            frame.anchoredPosition = (min + max) / 2;
            frame.sizeDelta = max - min;
        }
    }
}
