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

        CharacterController body;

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
        }
    }
}
