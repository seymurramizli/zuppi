using System;
using UnityEngine;
using UnityEngine.UI;

namespace Zuppi.Exploration
{
    public sealed class ForestSettings : MonoBehaviour
    {
        [SerializeField] GameObject panel;
        [SerializeField] TrailButton fromWalk;
        [SerializeField] TrailButton fromPause;
        [SerializeField] TrailButton done;
        [SerializeField] TrailButton[] textSizes;
        [SerializeField] TrailButton[] controlSizes;
        [SerializeField] TrailButton[] cameraSpeeds;
        [SerializeField] TrailButton[] effects;
        [SerializeField] Renderer[] ripples;

        Text[] labels;
        int[] baseSizes;
        TrailButton[] buttons;
        Vector2[] baseTargets;
        DragSurface movement;
        Transform picker;
        float textScale = 1;
        bool large;

        public float Sensitivity { get; private set; } = 1;
        public bool Open => panel && panel.activeSelf;
        public bool Ready => panel && fromWalk && fromPause && done &&
            Valid(textSizes, 3) && Valid(controlSizes, 2) && Valid(cameraSpeeds, 3) && Valid(effects, 2) &&
            ripples != null && ripples.Length > 0 && Array.TrueForAll(ripples, ripple => ripple);

        static bool Valid(TrailButton[] row, int count) => row != null && row.Length == count &&
            ChoiceRow.Valid(row);

        public void Bind(RectTransform area, DragSurface stick, Transform avatarPanel, Action<bool> show)
        {
            movement = stick;
            picker = avatarPanel;
            labels = area.GetComponentsInChildren<Text>(true);
            baseSizes = Array.ConvertAll(labels, label => label.fontSize);
            buttons = area.GetComponentsInChildren<TrailButton>(true);
            baseTargets = Array.ConvertAll(buttons, button => ((RectTransform)button.transform).sizeDelta);

            fromWalk.onClick.AddListener(() => show(true));
            fromPause.onClick.AddListener(() => show(true));
            done.onClick.AddListener(() => show(false));
            ChoiceRow.Bind(textSizes, 0, index =>
            {
                textScale = 1 + index * 0.25f;
                for (var i = 0; i < labels.Length; i++)
                    labels[i].fontSize = Mathf.RoundToInt(baseSizes[i] * textScale);
                Resize();
            });
            ChoiceRow.Bind(controlSizes, 0, index =>
            {
                large = index == 1;
                Resize();
            });
            ChoiceRow.Bind(cameraSpeeds, 1, index => Sensitivity = index switch
            {
                0 => 0.6f,
                1 => 1,
                _ => 1.4f
            });
            ChoiceRow.Bind(effects, 0, index =>
            {
                foreach (var ripple in ripples) ripple.enabled = index == 0;
                foreach (var button in buttons)
                {
                    var colors = button.colors;
                    colors.fadeDuration = index == 0 ? 0.1f : 0;
                    button.colors = colors;
                }
            });
        }

        public void Show(bool visible) => panel.SetActive(visible);

        void Resize()
        {
            movement.SetLarge(large);
            for (var i = 0; i < buttons.Length; i++)
            {
                var rect = (RectTransform)buttons[i].transform;
                var size = baseTargets[i];
                // Settings and appearance rows reserve the full label width at every scale.
                if (!rect.IsChildOf(panel.transform) && !rect.IsChildOf(picker))
                {
                    // The three top controls share one row even at tablet width.
                    const float maxWidthScale = 1.35f;
                    size.x *= Mathf.Clamp(textScale, large ? 1.2f : 1, maxWidthScale);
                }
                if (large) size.y += 16;
                rect.sizeDelta = size;
            }
        }
    }
}
