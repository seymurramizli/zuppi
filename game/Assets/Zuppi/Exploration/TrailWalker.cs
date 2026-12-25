using System;
using UnityEngine;

namespace Zuppi.Exploration
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class TrailWalker : MonoBehaviour
    {
        static readonly int Speed = Animator.StringToHash("Speed");

        [SerializeField] Animator animator;
        [SerializeField, Min(0.1f)] float runSpeed = 3.8f;
        [SerializeField, Min(1)] float turnSpeed = 540;
        [SerializeField, Min(0.01f)] float settleTime = 0.08f;

        // Slower drifting, such as sliding along a wall, makes no footsteps.
        const float SlowestStep = 0.5f;

        CharacterController body;
        int stride;

        // A foot touches the ground. The pace runs from 0 to 1 at full speed.
        public event Action<float> Stepped;

        public float RunSpeed => runSpeed;
        public bool Ready => body && animator && animator.runtimeAnimatorController;

        void Awake() => body = GetComponent<CharacterController>();

        // The controller overrides direct moves while it is enabled.
        public void Place(Vector3 position, float yaw)
        {
            body.enabled = false;
            transform.SetPositionAndRotation(position, Quaternion.Euler(0, yaw, 0));
            body.enabled = true;
            Physics.SyncTransforms();
        }

        public void Walk(Vector3 direction)
        {
            if (direction.sqrMagnitude > 0)
                transform.rotation = Quaternion.RotateTowards(transform.rotation,
                    Quaternion.LookRotation(direction), turnSpeed * Time.deltaTime);

            var start = transform.position;
            var velocity = Vector3.ClampMagnitude(direction, 1) * runSpeed;
            // The prototype is level. Keep contact without steps or jumping at the river edge.
            body.Move((velocity + Vector3.down) * Time.deltaTime);
            var travel = Vector3.ProjectOnPlane(transform.position - start, Vector3.up).magnitude;

            // Drive the stride from actual travel so the feet stop at obstacles.
            if (Time.deltaTime > 0)
                animator.SetFloat(Speed, travel / Time.deltaTime, settleTime, Time.deltaTime);

            // Both walk and run plant the left foot as the cycle starts and the right foot halfway through.
            var foot = Mathf.FloorToInt(animator.GetCurrentAnimatorStateInfo(0).normalizedTime * 2);
            if (foot == stride) return;
            stride = foot;
            var pace = animator.GetFloat(Speed);
            if (pace > SlowestStep) Stepped?.Invoke(Mathf.Clamp01(pace / runSpeed));
        }
    }
}
