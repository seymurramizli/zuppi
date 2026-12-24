using UnityEngine;

namespace Zuppi.Exploration
{
    // Presents the companion's movement. TrailCompanion alone decides where Zuppi goes.
    public sealed class CompanionMotion : MonoBehaviour
    {
        static readonly int Pace = Animator.StringToHash("Pace");

        [SerializeField] Animator animator;
        [SerializeField, Min(0.1f)] float walkSpeed = 1.2f;
        [SerializeField, Min(0.01f)] float settleTime = 0.12f;

        Vector3 last;

        void OnEnable() => last = transform.position;

        void LateUpdate()
        {
            if (!animator || Time.deltaTime <= 0) return;
            var step = transform.position - last;
            last = transform.position;
            step.y = 0;
            var pace = Mathf.Clamp01(step.magnitude / Time.deltaTime / walkSpeed);
            animator.SetFloat(Pace, pace, settleTime, Time.deltaTime);
        }
    }
}
