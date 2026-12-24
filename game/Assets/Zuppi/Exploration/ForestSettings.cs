using System;
using UnityEngine;
using UnityEngine.UI;
using Zuppi.Saves;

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

        static readonly int Still = Shader.PropertyToID("_ForestStill");

        Text[] labels;
        int[] baseSizes;
        TrailButton[] buttons;
        Vector2[] baseTargets;
        DragSurface movement;
        Transform[] reserved;
        Preferences chosen;
        float textScale = 1;
        bool large;

        public bool ReducedEffects => chosen.ReducedEffects;
        public float Sensitivity { get; private set; } = 1;
        public bool Open => panel && panel.activeSelf;
        public bool Ready => panel && fromWalk && fromPause && done &&
            Valid(textSizes, 3) && Valid(controlSizes, 2) && Valid(cameraSpeeds, 3) && Valid(effects, 2) &&
            ripples != null && ripples.Length > 0 && Array.TrueForAll(ripples, ripple => ripple);

        static bool Valid(TrailButton[] row, int count) => row != null && row.Length == count &&
            ChoiceRow.Valid(row);

        public void Bind(RectTransform area, DragSurface stick, Transform[] fixedLayouts, Action<bool> show,
            Preferences saved, Action<Preferences> keep)
        {
            movement = stick;
            reserved = fixedLayouts;
            chosen = saved;
            // Applying the saved choices below must not write them again.
            var bound = false;
            void Keep()
            {
                if (bound) keep(chosen);
            }

            labels = area.GetComponentsInChildren<Text>(true);
            baseSizes = Array.ConvertAll(labels, label => label.fontSize);
            buttons = area.GetComponentsInChildren<TrailButton>(true);
            baseTargets = Array.ConvertAll(buttons, button => ((RectTransform)button.transform).sizeDelta);

            fromWalk.onClick.AddListener(() => show(true));
            fromPause.onClick.AddListener(() => show(true));
            done.onClick.AddListener(() => show(false));
            ChoiceRow.Bind(textSizes, saved.TextSize, index =>
            {
                chosen.TextSize = index;
                textScale = 1 + index * 0.25f;
                for (var i = 0; i < labels.Length; i++)
                    labels[i].fontSize = Mathf.RoundToInt(baseSizes[i] * textScale);
                Resize();
                Keep();
            });
            ChoiceRow.Bind(controlSizes, saved.LargeControls ? 1 : 0, index =>
            {
                large = chosen.LargeControls = index == 1;
                Resize();
                Keep();
            });
            ChoiceRow.Bind(cameraSpeeds, saved.CameraSpeed, index =>
            {
                chosen.CameraSpeed = index;
                Sensitivity = index switch
                {
                    0 => 0.6f,
                    1 => 1,
                    _ => 1.4f
                };
                Keep();
            });
            ChoiceRow.Bind(effects, saved.ReducedEffects ? 1 : 0, index =>
            {
                chosen.ReducedEffects = index == 1;
                foreach (var ripple in ripples) ripple.enabled = index == 0;
                // Holds leaves, water and light rays still in the forest shaders.
                Shader.SetGlobalFloat(Still, index);
                foreach (var button in buttons)
                {
                    var colors = button.colors;
                    colors.fadeDuration = index == 0 ? 0.1f : 0;
                    button.colors = colors;
                }
                Keep();
            });
            bound = true;
        }

        public void Show(bool visible) => panel.SetActive(visible);

        void Resize()
        {
            movement.SetLarge(large);
            for (var i = 0; i < buttons.Length; i++)
            {
                var rect = (RectTransform)buttons[i].transform;
                var size = baseTargets[i];
                // Settings, appearance rows and the work board reserve the full label width at every scale.
                if (!rect.IsChildOf(panel.transform) && !Array.Exists(reserved, area => rect.IsChildOf(area)))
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
