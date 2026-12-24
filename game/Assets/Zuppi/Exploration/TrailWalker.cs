using UnityEngine;

namespace Zuppi.Exploration
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class TrailWalker : MonoBehaviour
    {
        [SerializeField] Transform leftLeg;
        [SerializeField] Transform rightLeg;
        [SerializeField] Transform leftArm;
        [SerializeField] Transform rightArm;
        [SerializeField, Min(0.1f)] float runSpeed = 3.8f;
        [SerializeField, Min(1)] float turnSpeed = 540;
        [SerializeField, Min(0.1f)] float strideLength = 1.45f;
        [SerializeField, Range(0, 50)] float strideAngle = 32;

        CharacterController body;
        float phase;
        float swing;

        public bool Ready => body && leftLeg && rightLeg && leftArm && rightArm;

        void Awake() => body = GetComponent<CharacterController>();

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

            // Drive the blockout's stride from actual travel so the feet stop at obstacles.
            phase += travel * (2 * Mathf.PI / strideLength);
            var target = travel > 0.0001f ? Mathf.Sin(phase) * strideAngle : 0;
            swing = Mathf.MoveTowards(swing, target, turnSpeed * Time.deltaTime);
            leftLeg.localRotation = rightArm.localRotation = Quaternion.Euler(swing, 0, 0);
            rightLeg.localRotation = leftArm.localRotation = Quaternion.Euler(-swing, 0, 0);
        }
    }
}
