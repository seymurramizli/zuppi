using UnityEngine;

namespace Zuppi.Exploration
{
    // A place in the far wood that a clue can lead to. It stays open once its clue is solved.
    public sealed class ClueSpotView : MonoBehaviour
    {
        [SerializeField] string id;
        [SerializeField] string group;
        // Swings open: a little door, or the lid of a chest.
        [SerializeField] Transform hinge;
        [SerializeField] Vector3 opened;
        [SerializeField] GameObject covered;
        [SerializeField] GameObject revealed;
        [SerializeField] Transform treasure;
        [SerializeField, Min(0.1f)] float seconds = 0.9f;

        const float Rise = 0.35f;

        Quaternion shut;
        Vector3 rest;
        bool bound;
        bool open;
        float clock = float.PositiveInfinity;

        public string Id => id;
        public string Group => group;
        public bool Opened => open;
        public bool Settled => float.IsPositiveInfinity(clock);
        // Where the gold ring lies, in front of the place.
        public Vector3 Front => transform.TransformPoint(new Vector3(0, 0, -1.25f));
        public bool Ready => !string.IsNullOrEmpty(id) && !string.IsNullOrEmpty(group) && (covered == null) == (revealed == null);

        void Remember()
        {
            if (bound) return;
            bound = true;
            if (hinge) shut = hinge.localRotation;
            if (treasure) rest = treasure.localPosition;
        }

        public void Show(bool solved, bool animate)
        {
            Remember();
            if (covered) covered.SetActive(!solved);
            if (revealed) revealed.SetActive(solved);
            if (solved == open) return;
            open = solved;
            clock = animate && solved ? 0 : float.PositiveInfinity;
            Place(animate && solved ? 0 : solved ? 1 : 0);
        }

        void Update()
        {
            if (Settled) return;
            clock += Time.deltaTime;
            var share = Mathf.Clamp01(clock / seconds);
            Place(share);
            if (share >= 1) clock = float.PositiveInfinity;
        }

        void Place(float share)
        {
            var ease = 1 - (1 - share) * (1 - share);
            if (hinge) hinge.localRotation = Quaternion.Slerp(Quaternion.identity, Quaternion.Euler(opened), ease) * shut;
            if (treasure) treasure.localPosition = rest + Vector3.down * ((1 - ease) * Rise);
        }
    }
}
