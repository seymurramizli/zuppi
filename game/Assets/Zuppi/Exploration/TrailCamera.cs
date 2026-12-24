using UnityEngine;

namespace Zuppi.Exploration
{
    [RequireComponent(typeof(Camera))]
    public sealed class TrailCamera : MonoBehaviour
    {
        [SerializeField, Min(1)] float distance = 4.6f;
        [SerializeField, Min(0)] float focusHeight = 1.38f;
        [SerializeField, Range(5, 45)] float pitch = 17;
        [SerializeField, Min(1)] float recenterSpeed = 165;
        [SerializeField, Min(0.01f)] float followTime = 0.09f;
        [SerializeField, Min(0.01f)] float recoveryTime = 0.25f;
        [SerializeField, Min(0.05f)] float clearance = 0.18f;
        [SerializeField, Min(0.5f)] float closeRange = 2.5f;
        [SerializeField, Min(0)] float closeLift = 1.25f;
        [SerializeField] LayerMask obstacles = Physics.DefaultRaycastLayers;

        Vector3 focus;
        Vector3 velocity;
        float arm;
        float recoveryVelocity;
        float yaw;
        float? recenterTarget;

        public Quaternion Heading => Quaternion.Euler(0, yaw, 0);

        public void SnapTo(Transform player)
        {
            yaw = player.eulerAngles.y;
            focus = player.position + Vector3.up * focusHeight;
            velocity = Vector3.zero;
            arm = distance;
            recoveryVelocity = 0;
            recenterTarget = null;
            PlaceCamera();
        }

        public void Recenter(float facing) => recenterTarget = facing;

        public void Turn(float delta)
        {
            if (delta != 0)
            {
                recenterTarget = null;
                yaw += delta;
            }
            else if (recenterTarget.HasValue)
            {
                yaw = Mathf.MoveTowardsAngle(yaw, recenterTarget.Value, recenterSpeed * Time.deltaTime);
                if (Mathf.Abs(Mathf.DeltaAngle(yaw, recenterTarget.Value)) < 0.01f)
                    recenterTarget = null;
            }
        }

        public void Follow(Vector3 position)
        {
            var target = position + Vector3.up * focusHeight;
            focus = Vector3.SmoothDamp(focus, target, ref velocity, followTime);
            // A cast starting inside a collider misses it. Keep the smoothed pivot in free space.
            if (Physics.CheckSphere(focus, clearance, obstacles, QueryTriggerInteraction.Ignore))
            {
                focus = target;
                velocity = Vector3.zero;
            }
            PlaceCamera();
        }

        void PlaceCamera()
        {
            var rotation = Quaternion.Euler(pitch, yaw, 0);
            var backwards = rotation * Vector3.back;
            var limit = distance;
            if (Physics.SphereCast(focus, clearance, backwards, out var hit, distance, obstacles,
                    QueryTriggerInteraction.Ignore))
                limit = hit.distance;

            // Shorten immediately at a trunk. Ease out only after the path is clear.
            if (limit <= arm)
            {
                arm = limit;
                recoveryVelocity = 0;
            }
            else
                arm = Mathf.SmoothDamp(arm, limit, ref recoveryVelocity, recoveryTime);

            var position = focus + backwards * arm;
            if (arm < closeRange)
            {
                // Looking down over the backpack keeps the camera out of the child's head.
                var lift = Mathf.SmoothStep(closeLift, 0, arm / closeRange);
                if (Physics.SphereCast(position, clearance, Vector3.up, out var ceiling, lift,
                        obstacles, QueryTriggerInteraction.Ignore))
                    lift = ceiling.distance;
                position += Vector3.up * lift;
                var aim = focus + Heading * Vector3.forward * (lift * 0.3f);
                if (aim != position) rotation = Quaternion.LookRotation(aim - position);
            }
            transform.SetPositionAndRotation(position, rotation);
        }
    }
}
