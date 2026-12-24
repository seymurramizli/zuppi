using System;
using System.Collections.Generic;
using UnityEngine;

namespace Zuppi.Exploration
{
    // Lays the chosen plan across the gap. One solid surface carries the child from the first frame.
    public sealed class BridgeDeck : MonoBehaviour
    {
        [SerializeField] Collider barrier;
        [SerializeField] Collider surface;
        [SerializeField] GameObject beams;
        [SerializeField] GameObject broadPlank;
        [SerializeField] GameObject narrowPlank;
        [SerializeField] GameObject band;
        [SerializeField, Min(0.1f)] float broadDepth = 0.6f;
        [SerializeField, Min(0.1f)] float narrowDepth = 0.29f;
        [SerializeField] float start = 13.02f;
        [SerializeField] float end = 16.98f;
        [SerializeField, Min(0)] float groupGap = 0.24f;
        [SerializeField, Min(0)] float bandOffset = 0.86f;
        [SerializeField, Min(0.05f)] float landing = 0.35f;
        [SerializeField, Min(0.01f)] float interval = 0.16f;

        readonly List<Transform> pieces = new List<Transform>();
        readonly List<Vector3> homes = new List<Vector3>();
        readonly List<Vector3> sizes = new List<Vector3>();
        readonly List<int> planks = new List<int>();
        float clock = float.PositiveInfinity;

        // Called with 0 for the first plank to settle, 1 for the next and so on. A finished deck appears without calls.
        public event Action<int> Landed;

        public bool Built { get; private set; }
        public bool Settled => float.IsPositiveInfinity(clock);
        public bool Ready => barrier && surface && beams && broadPlank && narrowPlank && band && end > start;

        public void Clear()
        {
            Built = false;
            barrier.enabled = true;
            surface.enabled = false;
            beams.SetActive(false);
        }

        public void Build(int groups, int perGroup, bool animate)
        {
            if (Built) return;
            Built = true;
            barrier.enabled = false;
            surface.enabled = true;
            beams.SetActive(true);

            var section = (end - start - (groups - 1) * groupGap) / groups;
            var depth = section / perGroup;
            var broad = Mathf.Abs(depth - broadDepth) < Mathf.Abs(depth - narrowDepth);
            for (var g = 0; g < groups; g++)
            {
                var near = start + g * (section + groupGap);
                for (var p = 0; p < perGroup; p++)
                {
                    var plank = Add(broad ? broadPlank : narrowPlank, "Plank", new Vector3(0, 0, near + (p + 0.5f) * depth));
                    // Leave a visible seam between planks, so a child can count them.
                    plank.localScale = new Vector3(1, 1, depth * 0.93f / (broad ? broadDepth : narrowDepth));
                    sizes.Add(plank.localScale);
                    planks.Add(pieces.Count - 1);
                }
                foreach (var side in new[] { -bandOffset, bandOffset })
                {
                    var tie = Add(band, "Band", new Vector3(side, 0, near + section / 2));
                    tie.localScale = new Vector3(1, 1, section);
                    sizes.Add(tie.localScale);
                }
            }
            clock = 0;
            Place(animate ? 0 : float.PositiveInfinity);
        }

        Transform Add(GameObject template, string label, Vector3 home)
        {
            var piece = Instantiate(template, transform).transform;
            piece.name = label;
            piece.gameObject.SetActive(true);
            pieces.Add(piece);
            homes.Add(home);
            return piece;
        }

        void Update()
        {
            if (Settled) return;
            var before = clock;
            var now = clock + Time.deltaTime;
            Place(now);
            for (var i = 0; i < planks.Count; i++)
            {
                var landed = planks[i] * interval + landing;
                if (landed > before && landed <= now) Landed?.Invoke(i);
            }
        }

        void Place(float time)
        {
            clock = time;
            var done = true;
            for (var i = 0; i < pieces.Count; i++)
            {
                var rest = Mathf.Clamp01((time - i * interval) / landing);
                if (rest < 1) done = false;
                var ease = 1 - (1 - rest) * (1 - rest);
                pieces[i].localPosition = homes[i] + Vector3.up * ((1 - ease) * 1.1f);
                pieces[i].localScale = sizes[i] * Mathf.Max(0.001f, ease);
            }
            if (done) clock = float.PositiveInfinity;
        }
    }
}
