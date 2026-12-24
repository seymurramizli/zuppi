using UnityEngine;

namespace Zuppi.Exploration
{
    public sealed class TrailCompanion : MonoBehaviour
    {
        [SerializeField, Min(0.1f)] float spacing = 0.86f;
        [SerializeField, Min(0.1f)] float height = 0.52f;
        [SerializeField, Min(0.01f)] float followTime = 0.16f;
        [SerializeField, Min(1)] float turnSpeed = 280;
        [SerializeField, Min(0.1f)] float clearance = 0.29f;
        [SerializeField, Min(1)] float catchUpDistance = 3;
        [SerializeField, Min(1)] float glideSpeed = 9;

        const float Shoulder = 90;
        Vector3 velocity;
        float side;
        float angle;

        public void StartBeside(Transform player)
        {
            angle = side = -Shoulder;
            velocity = Vector3.zero;
            var offset = Vector3.up * height - player.right * spacing;
            transform.SetPositionAndRotation(player.position + offset, player.rotation);
        }

        public void Follow(Transform player, Camera lens, Quaternion heading, Vector3? discovery)
        {
            var center = player.position + Vector3.up * height;
            if (discovery.HasValue)
            {
                // Leave the landmark side open. A small change in view should not swap shoulders.
                var lateral = Vector3.Dot(discovery.Value - center, heading * Vector3.right);
                if (Mathf.Abs(lateral) > clearance) side = lateral > 0 ? -Shoulder : Shoulder;
            }

            if (TryFindSpace(center, heading, out var destination))
                Glide(center, heading, destination, lens);

            var facing = discovery.HasValue ? discovery.Value - transform.position : player.forward;
            facing.y = 0;
            if (facing.sqrMagnitude > 0.001f)
                transform.rotation = Quaternion.RotateTowards(transform.rotation,
                    Quaternion.LookRotation(facing), turnSpeed * Time.deltaTime);
        }

        bool TryFindSpace(Vector3 center, Quaternion heading, out float destination)
        {
            destination = side;
            if (Clear(center, Offset(heading, side))) return true;
            if (Clear(center, Offset(heading, -side)))
            {
                side = -side;
                destination = side;
                return true;
            }

            // In a tight gap tuck behind the child, or wait where we are until the path opens.
            destination = 0;
            return Clear(center, Offset(heading, 0));
        }

        void Glide(Vector3 center, Quaternion heading, float destination, Camera lens)
        {
            var start = transform.position;
            var separated = (start - center).sqrMagnitude > catchUpDistance * catchUpDistance;
            if (separated && OutOfSight(lens, start))
            {
                angle = 0;
                start = center + Offset(heading, angle);
                velocity = Vector3.zero;
                separated = false;
            }

            // Cross behind the child as seen from the camera. Zero degrees points down the trail.
            angle = Mathf.MoveTowards(angle, destination, turnSpeed * Time.deltaTime);
            var offset = Offset(heading, angle);
            if (angle != destination && !Clear(center, offset))
            {
                angle = destination;
                offset = Offset(heading, angle);
            }

            var goal = center + offset;
            var next = Vector3.SmoothDamp(start, goal, ref velocity, followTime);
            // Limit lateral lag on a run so the explorer never overtakes their companion.
            if (!separated) next = Vector3.MoveTowards(goal, next, spacing * 0.2f);
            next = Vector3.MoveTowards(start, next, glideSpeed * Time.deltaTime);
            if (!Clear(center, next - center))
            {
                next = goal;
                velocity = Vector3.zero;
            }
            transform.position = next;
        }

        Vector3 Offset(Quaternion heading, float degrees) =>
            heading * Quaternion.Euler(0, degrees, 0) * Vector3.forward * spacing;

        static bool OutOfSight(Camera lens, Vector3 point)
        {
            var view = lens.WorldToViewportPoint(point);
            return view.z <= 0 || view.x < 0 || view.x > 1 || view.y < 0 || view.y > 1 ||
                Physics.Linecast(lens.transform.position, point, Physics.DefaultRaycastLayers,
                    QueryTriggerInteraction.Ignore);
        }

        bool Clear(Vector3 origin, Vector3 offset) =>
            !Physics.SphereCast(origin, clearance, offset.normalized, out _, offset.magnitude,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) &&
            !Physics.CheckSphere(origin + offset, clearance, Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore);
    }
}
