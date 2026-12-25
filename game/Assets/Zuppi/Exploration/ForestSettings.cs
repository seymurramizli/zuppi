using System;
using UnityEngine;
using UnityEngine.UI;
using Zuppi.Saves;

namespace Zuppi.Exploration
{
    public sealed class ForestSettings : MonoBehaviour
    {
        [Serializable]
        class SoundRow
        {
            public GameObject row;
            public Slider slider;
            public Text number;

            public bool Ready => row && slider && number;
            public Action<int> Hear { get; private set; }

            // Without anything to hear there is no level to choose.
            public void Bind(int saved, Action<int> hear, Action<int> chosen)
            {
                Hear = hear;
                slider.minValue = 0;
                slider.maxValue = ForestSounds.Loudest;
                slider.wholeNumbers = true;
                slider.SetValueWithoutNotify(saved);
                Write(saved);
                slider.onValueChanged.AddListener(value =>
                {
                    var volume = Mathf.RoundToInt(value);
                    Write(volume);
                    chosen(volume);
                    Hear?.Invoke(volume);
                });
            }

            void Write(int volume) => number.text = volume == 0 ? "Off" : volume.ToString();
        }

        [SerializeField] GameObject panel;
        [SerializeField] TrailButton fromWalk;
        [SerializeField] TrailButton fromPause;
        [SerializeField] TrailButton done;
        [SerializeField] TrailButton[] textSizes;
        [SerializeField] TrailButton[] controlSizes;
        [SerializeField] TrailButton[] cameraSpeeds;
        [SerializeField] TrailButton[] effects;
        [SerializeField] TrailButton turnPage;
        [SerializeField] Text turnPageLabel;
        [SerializeField] GameObject[] displayRows;
        [SerializeField] SoundRow music;
        [SerializeField] SoundRow sounds;
        [SerializeField] SoundRow voice;
        [SerializeField] GameObject readAloudRow;
        // On, then Off.
        [SerializeField] TrailButton[] readAloud;
        [SerializeField] Renderer[] ripples;

        static readonly int Still = Shader.PropertyToID("_ForestStill");

        Text[] labels;
        int[] baseSizes;
        TrailButton[] buttons;
        Vector2[] baseTargets;
        DragSurface movement;
        Transform[] reserved;
        Preferences chosen;
        Action<Preferences> keepChosen;
        bool levelMoved;
        bool soundPage;
        float textScale = 1;
        bool large;

        public bool ReducedEffects => chosen.ReducedEffects;
        public float Sensitivity { get; private set; } = 1;
        public bool Open => panel && panel.activeSelf;
        public bool Ready => panel && fromWalk && fromPause && done &&
            Valid(textSizes, 3) && Valid(controlSizes, 2) && Valid(cameraSpeeds, 3) && Valid(effects, 2) &&
            turnPage && turnPageLabel && displayRows != null && displayRows.Length > 0 &&
            Array.TrueForAll(displayRows, row => row) &&
            music != null && music.Ready && sounds != null && sounds.Ready && voice != null && voice.Ready &&
            readAloudRow && Valid(readAloud, 2) &&
            ripples != null && ripples.Length > 0 && Array.TrueForAll(ripples, ripple => ripple);

        static bool Valid(TrailButton[] row, int count) => row != null && row.Length == count &&
            ChoiceRow.Valid(row);

        public void Bind(RectTransform area, DragSurface stick, Transform[] fixedLayouts, Action<bool> show,
            Preferences saved, Action<Preferences> keep,
            Action<int> hearMusic, Action<int> hearSounds, Action<int> hearVoice, Action<bool> readLines)
        {
            movement = stick;
            reserved = fixedLayouts;
            chosen = saved;
            keepChosen = keep;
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
            ChoiceRow.Bind(readAloud, saved.ReadAloud ? 0 : 1, index =>
            {
                chosen.ReadAloud = index == 0;
                readLines(chosen.ReadAloud);
                Keep();
            });
            bound = true;

            music.Bind(saved.MusicVolume, hearMusic, volume =>
            {
                chosen.MusicVolume = volume;
                levelMoved = true;
            });
            sounds.Bind(saved.EffectsVolume, hearSounds, volume =>
            {
                chosen.EffectsVolume = volume;
                levelMoved = true;
            });
            voice.Bind(saved.VoiceVolume, hearVoice, volume =>
            {
                chosen.VoiceVolume = volume;
                levelMoved = true;
            });
            turnPage.gameObject.SetActive(hearMusic != null || hearSounds != null || hearVoice != null);
            turnPage.onClick.AddListener(() => Turn(!soundPage));
            Turn(false);
        }

        void Turn(bool toSound)
        {
            soundPage = toSound;
            turnPageLabel.text = toSound ? "Display" : "Sound";
            foreach (var row in displayRows) row.SetActive(!toSound);
            foreach (var level in new[] { music, sounds, voice }) level.row.SetActive(toSound && level.Hear != null);
            readAloudRow.SetActive(toSound && voice.Hear != null);
        }

        public void Show(bool visible)
        {
            if (visible && !Open) Turn(false);
            panel.SetActive(visible);
            // A drag passes many levels. Save the last one when the panel closes, including when the app is suspended.
            if (visible || !levelMoved) return;
            levelMoved = false;
            keepChosen(chosen);
        }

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
