using UnityEngine;

namespace Zuppi.Exploration
{
    [RequireComponent(typeof(Camera))]
    public sealed class TrailCamera : MonoBehaviour
    {
        [SerializeField, Min(1)] float distance = 4.6f;
        [SerializeField, Min(0)] float focusHeight = 1.38f;
        [SerializeField, Range(5, 45)] float pitch = 17;
        [SerializeField, Min(0)] float followTurn = 90;
        [SerializeField, Min(1)] float swingSpeed = 200;
        [SerializeField, Min(1)] float swingAcceleration = 800;
        [SerializeField, Min(0)] float dragPause = 1.2f;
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
        // The walking direction turns at once. The view catches up by easing swing to zero.
        float heading;
        float swing;
        float swingRate;
        float dragHold;
        bool reversing;

        public Quaternion Heading => Quaternion.Euler(0, heading, 0);
        public Quaternion View => Quaternion.Euler(0, heading + swing, 0);

        public void SnapTo(Transform player)
        {
            heading = player.eulerAngles.y;
            swing = swingRate = dragHold = 0;
            reversing = false;
            focus = player.position + Vector3.up * focusHeight;
            velocity = Vector3.zero;
            arm = distance;
            recoveryVelocity = 0;
            PlaceCamera();
        }

        public void Recenter(float facing)
        {
            dragHold = 0;
            Face(facing, 0);
        }

        // Turns the least it can to stop looking steeply down when something stands right behind the explorer.
        // A view the child has just chosen stays.
        public void MakeRoom(Vector3 position, float most)
        {
            // The smoothed focus still trails a little here, which is enough to miss a trunk.
            var from = position + Vector3.up * focusHeight;
            var widest = Room(from, heading);
            if (dragHold > 0 || widest >= closeRange) return;
            var best = heading;
            for (var turn = 15f; turn <= most; turn += 15)
            {
                foreach (var side in new[] { turn, -turn })
                {
                    var room = Room(from, heading + side);
                    if (room <= widest + 0.01f) continue;
                    widest = room;
                    best = heading + side;
                }
                if (widest >= distance) break;
            }
            if (best != heading) Face(best, 0);
        }

        // How far the camera could stand back with the view turned this way.
        float Room(Vector3 from, float facing) => Physics.SphereCast(from, clearance, Quaternion.Euler(pitch, facing, 0) * Vector3.back,
            out var hit, distance, obstacles, QueryTriggerInteraction.Ignore) ? hit.distance : distance;

        public void Turn(float delta)
        {
            if (delta == 0)
            {
                dragHold -= Time.deltaTime;
                return;
            }
            // A finger on the view takes over from any automatic turn.
            dragHold = dragPause;
            heading += delta;
        }

        // Turns stick input into a walking direction and brings the view around behind it.
        public Vector3 Steer(Vector2 stick, float pace)
        {
            if (stick == Vector2.zero)
            {
                reversing = false;
                return Vector3.zero;
            }
            if (stick.y >= 0) reversing = false;
            else if (!reversing && Mathf.Abs(stick.x) < -stick.y * 0.6f)
            {
                reversing = true;
                Face(heading + 180, stick.x);
            }
            // Holding the stick back keeps walking the new way instead of turning again.
            if (reversing) stick.y = -stick.y;

            var direction = Heading * new Vector3(stick.x, 0, stick.y);
            if (dragHold <= 0)
                heading += followTurn * pace * Mathf.Clamp(stick.x, -1, 1) * Time.deltaTime;
            return direction;
        }

        void Face(float target, float side)
        {
            swing = Mathf.DeltaAngle(target, heading + swing);
            // For a full turn, go around the side the stick leans toward.
            if (Mathf.Abs(swing) > 179) swing = side < 0 ? 180 : -180;
            heading = target;
            swingRate = 0;
        }

        void Swing()
        {
            if (swing == 0) return;
            var speed = Mathf.Lerp(swingSpeed * 0.2f, swingSpeed, Mathf.Abs(swing) / 45);
            swingRate = Mathf.MoveTowards(swingRate, speed, swingAcceleration * Time.deltaTime);
            swing = Mathf.MoveTowards(swing, 0, swingRate * Time.deltaTime);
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
            Swing();
            PlaceCamera();
        }

        void PlaceCamera()
        {
            var rotation = Quaternion.Euler(pitch, heading + swing, 0);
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
                var aim = focus + View * Vector3.forward * (lift * 0.3f);
                if (aim != position) rotation = Quaternion.LookRotation(aim - position);
            }
            transform.SetPositionAndRotation(position, rotation);
        }
    }
}
