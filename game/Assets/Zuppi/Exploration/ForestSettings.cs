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
        // Stick, then Tap.
        [SerializeField] TrailButton[] walkStyles;
        // Standard, then Simple.
        [SerializeField] TrailButton[] screens;
        // Display, Walking, Sound and Words.
        [SerializeField] TrailButton[] tabs;
        [SerializeField] GameObject[] displayRows;
        [SerializeField] GameObject[] walkingRows;
        [SerializeField] SoundRow music;
        [SerializeField] SoundRow sounds;
        [SerializeField] SoundRow voice;
        // Names who made the recordings. The park service asks for this.
        [SerializeField] GameObject credits;
        [SerializeField] GameObject[] wordsRows;
        // On, then Off.
        [SerializeField] TrailButton[] readAloud;
        [SerializeField] TrailButton[] subtitles;
        // Buttons a simple screen leaves out while walking. Pause still leads to Settings.
        [SerializeField] GameObject[] extras;
        [SerializeField] RectTransform goal;
        [SerializeField] Animator keeper;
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
        float goalHeight;
        float textScale = 1;
        bool large;

        public bool ReducedEffects => chosen.ReducedEffects;
        public bool TapToWalk => chosen.TapToWalk;
        public bool SimpleScreen => chosen.SimpleScreen;
        public float Sensitivity { get; private set; } = 1;
        public bool Open => panel && panel.activeSelf;
        public bool Ready => panel && fromWalk && fromPause && done &&
            Valid(textSizes, 3) && Valid(controlSizes, 2) && Valid(cameraSpeeds, 3) && Valid(effects, 2) &&
            Valid(walkStyles, 2) && Valid(tabs, 4) && Valid(screens, 2) && Valid(displayRows) && Valid(walkingRows) &&
            music != null && music.Ready && sounds != null && sounds.Ready && voice != null && voice.Ready && credits &&
            Valid(wordsRows) && Valid(readAloud, 2) && Valid(subtitles, 2) && Valid(extras) && goal && keeper &&
            ripples != null && ripples.Length > 0 && Array.TrueForAll(ripples, ripple => ripple);

        static bool Valid(TrailButton[] row, int count) => row != null && row.Length == count &&
            ChoiceRow.Valid(row);

        static bool Valid(GameObject[] rows) => rows != null && rows.Length > 0 && Array.TrueForAll(rows, row => row);

        public void Bind(RectTransform area, DragSurface stick, Transform[] fixedLayouts, Action<bool> show,
            Preferences saved, Action<Preferences> keep,
            Action<int> hearMusic, Action<int> hearSounds, Action<int> hearVoice, Action<bool> readLines,
            Action<bool> showWords)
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
            ChoiceRow.Bind(walkStyles, saved.TapToWalk ? 1 : 0, index =>
            {
                chosen.TapToWalk = index == 1;
                Keep();
            });
            ChoiceRow.Bind(effects, saved.ReducedEffects ? 1 : 0, index =>
            {
                chosen.ReducedEffects = index == 1;
                Settle();
                foreach (var button in buttons)
                {
                    var colors = button.colors;
                    colors.fadeDuration = index == 0 ? 0.1f : 0;
                    button.colors = colors;
                }
                Keep();
            });
            goalHeight = goal.anchoredPosition.y;
            ChoiceRow.Bind(screens, saved.SimpleScreen ? 1 : 0, index =>
            {
                var simple = chosen.SimpleScreen = index == 1;
                foreach (var extra in extras) extra.SetActive(!simple);
                // The goal takes the corner that the Settings button leaves free.
                goal.anchoredPosition = new Vector2(goal.anchoredPosition.x, simple ? -28 : goalHeight);
                keeper.speed = simple ? 0 : 1;
                Settle();
                Keep();
            });
            ChoiceRow.Bind(subtitles, saved.Subtitles ? 0 : 1, index =>
            {
                chosen.Subtitles = index == 0;
                showWords(chosen.Subtitles);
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
            tabs[2].gameObject.SetActive(hearMusic != null || hearSounds != null || hearVoice != null);
            tabs[3].gameObject.SetActive(hearVoice != null);
            for (var i = 0; i < tabs.Length; i++)
            {
                var page = i;
                tabs[i].onClick.AddListener(() => Turn(page));
            }
            Turn(0);
        }

        // Holds leaves, water and light rays still in the forest shaders.
        void Settle()
        {
            var still = chosen.ReducedEffects || chosen.SimpleScreen;
            foreach (var ripple in ripples) ripple.enabled = !still;
            Shader.SetGlobalFloat(Still, still ? 1 : 0);
        }

        void Turn(int page)
        {
            for (var i = 0; i < tabs.Length; i++) ChoiceRow.Mark(tabs[i], i == page);
            foreach (var row in displayRows) row.SetActive(page == 0);
            foreach (var row in walkingRows) row.SetActive(page == 1);
            foreach (var level in new[] { music, sounds, voice }) level.row.SetActive(page == 2 && level.Hear != null);
            credits.SetActive(page == 2);
            foreach (var row in wordsRows) row.SetActive(page == 3);
        }

        public void Show(bool visible)
        {
            if (visible && !Open) Turn(0);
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
