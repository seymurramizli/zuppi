using System.Collections.Generic;
using UnityEngine;

namespace Zuppi.Exploration
{
    // Walks the explorer to a tapped place. It steers like a thumb on the stick, so walking and the view feel the same.
    public sealed class TrailGuide : MonoBehaviour
    {
        [SerializeField] TrailWalker walker;
        [SerializeField] TrailCamera view;
        [SerializeField] ForestFocus focus;
        [SerializeField] GameObject marker;
        // The forest floor from above, in metres.
        [SerializeField] Rect area = new Rect(-13, -8.5f, 22.5f, 48.5f);
        [SerializeField, Min(0.05f)] float cell = 0.25f;
        // Wider than the explorer, so a route never brushes a tree.
        [SerializeField, Min(0.1f)] float room = 0.42f;
        // Close enough to a landmark to act on it.
        [SerializeField, Min(0.1f)] float beside = 1.6f;
        [SerializeField, Min(1)] float farthest = 40;

        // Give up when something unexpected blocks the way.
        const float Patience = 0.5f;
        // A little more than the ring's radius.
        const float Inside = 0.75f;
        // The ring's radius and half a body, with an arm out.
        const float Apart = 1;
        static readonly int Reach = Shader.PropertyToID("_Reach");

        readonly List<Vector2> route = new List<Vector2>();
        readonly Collider[] touching = new Collider[8];
        MaterialPropertyBlock look;
        Renderer ring;
        TrailMap map;
        int next;
        Vector2? facing;
        bool turning;
        float closest;
        float waited;

        public bool Ready => walker && view && focus && marker && area.width > 0 && area.height > 0;
        public bool Leading => route.Count > 0;

        Vector2 Here => Flat(walker.transform.position);

        static Vector2 Flat(Vector3 point) => new Vector2(point.x, point.z);

        public void Use(bool on)
        {
            if (!on)
            {
                Stop();
                map = null;
            }
            else if (map == null) Survey();
        }

        // Looks again at where the explorer can stand, as when the bridge opens.
        public void Survey() => map = new TrailMap(area, cell, Clear);

        public void Resurvey()
        {
            if (map != null) Survey();
        }

        bool Clear(Vector2 point)
        {
            var ground = new Vector3(point.x, 0, point.y);
            if (!Physics.Raycast(ground + Vector3.up * 0.3f, Vector3.down, 0.6f, Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore)) return false;
            // Invisible boundaries are on the layer that ray casts skip, so check every layer here.
            var count = Physics.OverlapCapsuleNonAlloc(ground + Vector3.up * (room + 0.05f), ground + Vector3.up * 1.1f,
                room, touching, Physics.AllLayers, QueryTriggerInteraction.Ignore);
            for (var i = 0; i < count; i++)
                if (!touching[i].transform.IsChildOf(walker.transform)) return false;
            return true;
        }

        // Every tap leads somewhere safe. Water, trees and sky lead to the closest place the explorer can reach.
        public void Go(Vector2 screen, Camera camera)
        {
            if (map == null) return;
            Stop();
            var landmark = focus.At(screen, walker.transform.position, camera);
            var found = landmark.HasValue
                ? map.Route(Here, Flat(landmark.Value), route, beside, point => focus.Sees(point, landmark.Value))
                : map.Route(Here, Flat(Aim(camera.ScreenPointToRay(screen))), route);
            if (!found) return;
            if (landmark.HasValue) facing = Flat(landmark.Value);
            var end = route[route.Count - 1];
            marker.transform.position = new Vector3(end.x, marker.transform.position.y, end.y);
            marker.SetActive(true);
        }

        Vector3 Aim(Ray ray)
        {
            if (Physics.Raycast(ray, out var hit, farthest, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                return hit.point;
            var ground = ray.direction.y < 0 ? -ray.origin.y / ray.direction.y : farthest;
            return ray.GetPoint(Mathf.Min(ground, farthest));
        }

        public void Stop()
        {
            route.Clear();
            next = 0;
            facing = null;
            turning = false;
            closest = float.PositiveInfinity;
            waited = 0;
            if (marker) marker.SetActive(false);
        }

        // The ring shows through nearby plants. Let less through as someone comes close, so it never covers their legs.
        public void KeepBehind(Vector3 companion)
        {
            if (!marker.activeSelf) return;
            if (!ring) ring = marker.GetComponent<Renderer>();
            look ??= new MaterialPropertyBlock();
            var place = Flat(marker.transform.position);
            var gap = Mathf.Min((Here - place).magnitude, (Flat(companion) - place).magnitude) - Apart;
            look.SetFloat(Reach, Mathf.Clamp01(gap));
            ring.SetPropertyBlock(look);
        }

        // Returns the stick position that brings the explorer closer, or zero after arriving.
        public Vector2 Lead()
        {
            if (!Leading || Time.deltaTime <= 0) return Vector2.zero;
            if (turning) return Turn();

            var last = route.Count - 1;
            while (next < last && (route[next] - Here).magnitude < 0.12f)
            {
                next++;
                closest = float.PositiveInfinity;
            }
            var way = route[next] - Here;
            var distance = way.magnitude;
            if (next == last && distance < 0.06f) return Arrive();
            // The explorer is stepping into the ring. It would cover their boots.
            if (next == last && distance < Inside) marker.SetActive(false);

            if (distance < closest - 0.02f)
            {
                closest = distance;
                waited = 0;
            }
            else if ((waited += Time.deltaTime) > Patience) return Arrive();

            // Slow down for the last steps, and never step past the place.
            var pace = next == last ? Mathf.Clamp(distance / 0.6f, 0.3f, 1) : 1;
            return Stick(way, Mathf.Min(pace, distance / (walker.RunSpeed * Time.deltaTime)));
        }

        Vector2 Arrive()
        {
            if (!facing.HasValue)
            {
                Stop();
                view.MakeRoom(walker.transform.position, 180);
                return Vector2.zero;
            }
            turning = true;
            marker.SetActive(false);
            // Bring the landmark into view when the route ended beside it.
            var way = facing.Value - Here;
            var yaw = Mathf.Atan2(way.x, way.y) * Mathf.Rad2Deg;
            if (Mathf.Abs(Mathf.DeltaAngle(view.Heading.eulerAngles.y, yaw)) > 25) view.Recenter(yaw);
            // Turn less here, so the landmark stays in view.
            view.MakeRoom(walker.transform.position, 30);
            return Turn();
        }

        // The smallest nudge turns the explorer on the spot.
        Vector2 Turn()
        {
            var way = facing.Value - Here;
            if (Vector2.Angle(Flat(walker.transform.forward), way) > 4) return Stick(way, 0.01f);
            Stop();
            return Vector2.zero;
        }

        Vector2 Stick(Vector2 way, float pace)
        {
            var local = Quaternion.Inverse(view.Heading) * new Vector3(way.x, 0, way.y);
            return Flat(local).normalized * pace;
        }
    }
}
