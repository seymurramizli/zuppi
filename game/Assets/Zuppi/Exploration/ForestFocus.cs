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
            public string id;
            public string verb;

            public Vector3 Center => bounds.bounds.center;
            public bool Ready => bounds && !string.IsNullOrWhiteSpace(id) && !string.IsNullOrWhiteSpace(verb);
        }

        [SerializeField] Landmark[] landmarks;
        [SerializeField] Transform fern;
        [SerializeField, Min(0.1f)] float fernReach = 2.6f;
        [SerializeField, Min(0.1f)] float reach = 2;
        [SerializeField, Min(0.1f)] float release = 2.5f;
        [SerializeField] RectTransform frame;
        [SerializeField] TrailButton action;
        [SerializeField] Text verb;

        Landmark current;
        Landmark requested;

        // Whether Zuppi may point out the ferns, which have nothing to do there.
        public bool NoticesFerns { get; set; } = true;

        public bool Ready => fern && fernReach > 0 && landmarks != null && landmarks.Length > 0 &&
            Array.TrueForAll(landmarks, item => item != null && item.Ready) &&
            reach > 0 && release >= reach && frame && action && verb;

        public void Bind()
        {
            action.onClick.AddListener(Request);
            Clear();
        }

        public void SetVerb(string id, string text)
        {
            var item = Array.Find(landmarks, landmark => landmark.id == id);
            if (item == null) throw new ArgumentException("Unknown landmark " + id);
            item.verb = text;
            if (item == current) verb.text = text;
        }

        public void Clear()
        {
            current = requested = null;
            action.gameObject.SetActive(false);
            frame.gameObject.SetActive(false);
        }

        public void Request() => requested = current;

        // Recheck reach and sight after this frame's movement, before honoring a tap.
        // Returns the landmark the child chose to visit, if any.
        public string Refresh(Vector3 position, Camera camera, out Vector3? discovery)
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

            if (current == null) return null;
            FrameTarget(camera, current.bounds);
            if (requested != current) return null;

            var visited = current.id;
            Clear();
            return visited;
        }

        // The landmark under a tap. From afar there is room around it for a small finger. Up close only the landmark
        // itself counts, so the child can tap the ground beside it to walk on.
        public Vector3? At(Vector2 screen, Vector3 position, Camera camera)
        {
            const float padding = 20;
            var parent = (RectTransform)frame.parent;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, screen, null, out var point);
            if (Physics.Raycast(camera.ScreenPointToRay(screen), out var hit, camera.farClipPlane, Physics.DefaultRaycastLayers,
                    QueryTriggerInteraction.Ignore) &&
                Array.Find(landmarks, item => item.bounds == hit.collider) is { } touched) return touched.Center;
            Vector3? found = null;
            var nearest = float.PositiveInfinity;
            foreach (var item in landmarks)
            {
                var away = Vector3.ProjectOnPlane(item.Center - position, Vector3.up);
                if (!Present(item) || away.magnitude <= release || !Outline(camera, item.bounds, padding, out var min, out var max) ||
                    !Rect.MinMaxRect(min.x, min.y, max.x, max.y).Contains(point) ||
                    !Unblocked(camera.transform.position, item)) continue;
                var distance = (item.Center - camera.transform.position).sqrMagnitude;
                if (distance >= nearest) continue;
                nearest = distance;
                found = item.Center;
            }
            return found;
        }

        // Whether nothing stands between a place on the ground and a landmark's center.
        public bool Sees(Vector2 place, Vector3 center)
        {
            var item = Array.Find(landmarks, landmark => landmark.Center == center);
            return item != null && Unblocked(new Vector3(place.x, 1.2f, place.y), item);
        }

        static bool Present(Landmark item) => item.bounds && item.bounds.enabled && item.bounds.gameObject.activeInHierarchy;

        static bool Unblocked(Vector3 eye, Landmark item) => !Physics.Linecast(eye, item.Center, out var hit,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || hit.collider == item.bounds;

        Vector3? NearbyFern(Vector3 position)
        {
            // The clearing has no action or message. Zuppi can still notice it.
            if (!NoticesFerns || !fern.gameObject.activeInHierarchy ||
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
                if (!Present(item)) continue;
                var center = item.Center;
                var delta = center - position;
                var distanceSquared = delta.x * delta.x + delta.z * delta.z;
                var limitSquared = item == current ? release * release : nearestSquared;
                if (distanceSquared > limitSquared) continue;

                var point = camera.WorldToScreenPoint(center);
                if (point.z <= camera.nearClipPlane ||
                    !RectTransformUtility.RectangleContainsScreenPoint((RectTransform)frame.parent, point)) continue;
                if (!Unblocked(camera.transform.position, item)) continue;

                if (item == current) return current;
                nearest = item;
                nearestSquared = distanceSquared;
            }
            return nearest;
        }

        void FrameTarget(Camera camera, BoxCollider box)
        {
            Outline(camera, box, 10, out var min, out var max);
            frame.anchoredPosition = (min + max) / 2;
            frame.sizeDelta = max - min;
        }

        // Projects the oriented box, so the result fits even a long, angled stack. False when part of it is behind the camera.
        bool Outline(Camera camera, BoxCollider box, float padding, out Vector2 min, out Vector2 max)
        {
            var parent = (RectTransform)frame.parent;
            var ahead = true;
            min = Vector2.positiveInfinity;
            max = Vector2.negativeInfinity;
            var half = box.size * 0.5f;
            for (var i = 0; i < 8; i++)
            {
                var offset = new Vector3((i & 1) == 0 ? -half.x : half.x,
                    (i & 2) == 0 ? -half.y : half.y, (i & 4) == 0 ? -half.z : half.z);
                var world = box.transform.TransformPoint(box.center + offset);
                var screen = camera.WorldToScreenPoint(world);
                ahead &= screen.z > camera.nearClipPlane;
                min = Vector2.Min(min, screen);
                max = Vector2.Max(max, screen);
            }

            RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, min, null, out var lower);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, max, null, out var upper);
            min = Vector2.Max(lower - Vector2.one * padding, parent.rect.min);
            max = Vector2.Min(upper + Vector2.one * padding, parent.rect.max);
            return ahead;
        }
    }
}
