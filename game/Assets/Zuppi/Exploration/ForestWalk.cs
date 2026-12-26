using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Zuppi.Exploration
{
    public sealed class ForestWalk : MonoBehaviour
    {
        // A clear place to stand near each landmark, for returning after a break.
        [Serializable]
        struct SafePlace
        {
            public string id;
            public Vector3 position;
            public float yaw;
            public bool acrossTheBridge;
        }

        [SerializeField] TrailWalker player;
        [SerializeField] TrailCamera view;
        [SerializeField] TrailCompanion companion;
        [SerializeField] AvatarPicker picker;
        [SerializeField] RectTransform safeArea;
        [SerializeField] GameObject controls;
        [SerializeField] DragSurface moveZone;
        [SerializeField] DragSurface lookZone;
        [SerializeField] TrailButton recenter;
        [SerializeField] TrailButton pause;
        [SerializeField] TrailButton resume;
        [SerializeField] TrailButton newAdventure;
        [SerializeField] NotePanel confirm;
        [SerializeField] ForestFocus focus;
        [SerializeField] TrailGuide guide;
        [SerializeField] ForestSettings settings;
        [SerializeField] BridgeStory story;
        [SerializeField] ForestSounds sounds;
        [SerializeField] ForestMusic music;
        [SerializeField] BoardVoice voice;
        [SerializeField] Transform workBoard;
        [SerializeField] Transform clueCard;
        [SerializeField] SafePlace[] places;
        [SerializeField, Min(0.1f)] float placeReach = 1.6f;
        [SerializeField] GameObject pausePanel;
        [SerializeField, Min(1)] float dragDegreesPerScreenHeight = 140;
        [SerializeField, Min(1)] float stickDegreesPerSecond = 110;

        InputAction move;
        InputAction look;
        InputAction interact;
        InputAction cancel;
        Camera worldCamera;
        bool paused;
        bool ready;
        bool waitForRelease;
        bool choosing = true;
        Rect lastSafeArea;
        Vector2 lastScreenSize;

        public bool Paused => paused || (settings && settings.Open);

        void Start()
        {
            move = InputSystem.actions?.FindAction("Player/Move");
            look = InputSystem.actions?.FindAction("Player/Look");
            interact = InputSystem.actions?.FindAction("Player/Interact");
            cancel = InputSystem.actions?.FindAction("UI/Cancel");
            if (view) worldCamera = view.GetComponent<Camera>();
            var appearance = player ? player.GetComponent<ExplorerAppearance>() : null;
            if (!player || !player.Ready || !view || !companion || !picker ||
                !picker.ReadyFor(appearance) || !safeArea || !controls ||
                !moveZone || !moveZone.HasStick || !lookZone || !lookZone.IsLookSurface ||
                !recenter || !pause || !resume || !pausePanel ||
                !newAdventure || !confirm || !confirm.Ready ||
                !focus || !focus.Ready || !guide || !guide.Ready || !settings || !settings.Ready || !worldCamera ||
                !story || !story.Ready || !voice || !voice.Ready || !workBoard || !clueCard || places == null || places.Length == 0 ||
                move == null || look == null || interact == null || cancel == null)
            {
                Debug.LogError("Check the forest walker, avatar, camera, companion, controls, landmarks, " +
                    "settings and input actions.", this);
                if (picker) picker.gameObject.SetActive(false);
                if (controls) controls.SetActive(false);
                if (pause) pause.gameObject.SetActive(false);
                enabled = false;
                return;
            }

            // The forest works in silence, so missing sounds never stop play.
            if (!sounds || !sounds.Ready)
            {
                Debug.LogWarning("Check the forest sounds. Playing without them.", this);
                sounds = null;
            }
            if (!music || !music.Ready)
            {
                Debug.LogWarning("Check the forest music. Playing without it.", this);
                music = null;
            }

            recenter.onClick.AddListener(Recenter);
            pause.onClick.AddListener(Pause);
            resume.onClick.AddListener(Resume);
            newAdventure.onClick.AddListener(AskToStartOver);
            confirm.Bind(UpdatePanels);
            focus.Bind();
            ready = true;
            story.Bind(UpdatePanels, () => { if (sounds) sounds.Uncover(); }, FaceTheBridge, () => settings.ReducedEffects);
            var saved = story.Journal.Current;
            picker.Bind(appearance, saved.Avatar, () => ShowSettings(true), Explore);
            settings.Bind(safeArea, moveZone, new[] { picker.transform, workBoard, clueCard }, ShowSettings, saved.Preferences,
                chosen => story.Keep(save =>
                {
                    save.Preferences = chosen;
                    return save;
                }), music ? HearMusic : null, sounds ? HearSounds : null, voice.HasLines ? HearVoice : null, voice.ReadAloud, voice.ShowWords);
            if (sounds) sounds.Bind(saved.Preferences.EffectsVolume);
            if (music) music.Bind(saved.Preferences.MusicVolume);
            voice.SetVolume(saved.Preferences.VoiceVolume);
            UpdatePanels();
            FitSafeArea();
        }

        void LateUpdate()
        {
            FitSafeArea();
            var keyboard = Keyboard.current;
            if (cancel.WasPressedThisFrame())
            {
                if (confirm.Open) confirm.Dismiss();
                else if (settings.Open) ShowSettings(false);
                else if (paused) Resume();
                else if (story.Busy) story.Dismiss();
                else Pause();
                return;
            }
            if (Paused || !choosing && story.Busy) return;
            if (choosing)
            {
                picker.Pose(player.transform, companion.transform, worldCamera);
                return;
            }
            if (!waitForRelease && interact.WasPressedThisFrame()) focus.Request();
            if (keyboard?.rKey.wasPressedThisFrame == true) Recenter();

            var motion = move.ReadValue<Vector2>();
            // Mouse drag is already delivered by the right surface. Ignore unpressed mouse motion.
            float axis = look.activeControl?.device is Gamepad ? look.ReadValue<Vector2>().x : 0;
            if (waitForRelease)
            {
                waitForRelease = motion != Vector2.zero || axis != 0;
                motion = Vector2.zero;
                axis = 0;
            }
            var turn = lookZone.ConsumeTurn() * dragDegreesPerScreenHeight +
                axis * stickDegreesPerSecond * Time.deltaTime;
            view.Turn(turn * settings.Sensitivity);
            var tap = moveZone.ConsumeTap() ?? lookZone.ConsumeTap();

            if (moveZone.Movement != Vector2.zero) motion = moveZone.Movement;
            else if (keyboard?.shiftKey.isPressed == true) motion *= 0.5f;
            // Walking by hand always takes over from a tapped place.
            if (motion != Vector2.zero) guide.Stop();
            else
            {
                if (tap.HasValue) guide.Go(tap.Value, worldCamera);
                motion = guide.Lead();
            }
            player.Walk(view.Steer(motion, settings.Sensitivity));
            view.Follow(player.transform.position);
            var visited = focus.Refresh(player.transform.position, worldCamera, out var discovery);
            companion.Follow(player.transform, worldCamera, view.View, story.Pointing ?? discovery);
            guide.KeepBehind(companion.transform.position);
            if (visited != null) story.Visit(visited);
            else RememberPlace();
        }

        void Explore()
        {
            if (!choosing || Paused) return;
            choosing = false;
            var place = Array.Find(places, item => item.id == story.Journal.Current.Landmark);
            if (place.id == null || place.acrossTheBridge && !story.Completed) place = places[0];
            StandAt(place);
            story.Keep(save =>
            {
                save.Avatar = picker.Choice;
                save.Landmark = place.id;
                return save;
            });
            story.Begin();
            UpdatePanels();
        }

        void StandAt(SafePlace place)
        {
            player.Place(place.position, place.yaw);
            companion.StartBeside(player.transform);
            view.SnapTo(player.transform);
        }

        // The board covers this step, so the child looks up to see the finished crossing.
        void FaceTheBridge()
        {
            StandAt(Array.Find(places, item => item.id == "bridge"));
            guide.Resurvey();
            // Reduced effects skips the falling planks and their knocks. One knock marks the finished bridge.
            if (sounds && settings.ReducedEffects) sounds.Knock();
        }

        // Let the child hear each new level.
        void HearMusic(int volume)
        {
            music.SetVolume(volume);
            music.Preview();
        }

        void HearSounds(int volume)
        {
            sounds.SetVolume(volume);
            sounds.Knock();
        }

        void HearVoice(int volume)
        {
            voice.SetVolume(volume);
            voice.Sample();
        }

        void RememberPlace()
        {
            foreach (var place in places)
            {
                if ((place.position - player.transform.position).sqrMagnitude > placeReach * placeReach) continue;
                if (place.id != story.Journal.Current.Landmark)
                    story.Keep(save =>
                    {
                        save.Landmark = place.id;
                        return save;
                    });
                return;
            }
        }

        void FitSafeArea()
        {
            if (Screen.width <= 0 || Screen.height <= 0) return;
            var rect = Screen.safeArea;
            var size = new Vector2(Screen.width, Screen.height);
            if (lastSafeArea == rect && lastScreenSize == size) return;
            lastSafeArea = rect;
            lastScreenSize = size;
            safeArea.anchorMin = rect.min / size;
            safeArea.anchorMax = rect.max / size;
        }

        void Recenter() => view.Recenter(player.transform.eulerAngles.y);

        void Pause()
        {
            paused = true;
            if (confirm.Open) confirm.Dismiss();
            settings.Show(false);
            story.Flush();
            UpdatePanels();
        }

        void Resume()
        {
            paused = false;
            // Sound starts again first, so the child hears what a late save brings.
            UpdatePanels();
            story.Return();
        }

        // Back always keeps the adventure. Only the second button gives it up.
        void AskToStartOver()
        {
            confirm.Ask("New adventure", "This adventure will be gone. Start a new one?",
                "Start\nnew", StartOver, "Keep\nmine", null);
            UpdatePanels();
        }

        void StartOver()
        {
            // When another adventure has come back, trying again cannot help. Open that one.
            if (!story.Journal.StartOver() && !story.Journal.Replaced)
            {
                confirm.Ask("New adventure", "We couldn't save yet. Your adventure is safe.",
                    "Try\nagain", StartOver, "Keep\nmine", null);
                return;
            }
            // Reopen the forest from the save, as a launch does. Ignore input until then.
            ready = false;
            enabled = false;
            SceneManager.LoadScene(gameObject.scene.buildIndex);
        }

        void ShowSettings(bool show)
        {
            settings.Show(show);
            UpdatePanels();
        }

        void UpdatePanels()
        {
            if (!ready) return;
            var walking = !Paused && !story.Busy && !choosing;
            if (!walking)
            {
                waitForRelease = true;
                focus.Clear();
                guide.Stop();
            }
            else
            {
                UseTaps(settings.TapToWalk);
                focus.NoticesFerns = !settings.SimpleScreen;
            }
            picker.gameObject.SetActive(choosing && !Paused && !story.Busy);
            controls.SetActive(walking);
            pause.CancelPress();
            pause.gameObject.SetActive(!Paused && !choosing);
            pausePanel.SetActive(paused && !settings.Open && !confirm.Open);
            // Before the first Explore there is no adventure to replace.
            newAdventure.gameObject.SetActive(story.Journal.Current.Avatar.HasValue);
            story.Allow(!Paused, !choosing);
            if (sounds) sounds.Hold(paused && !settings.Open);
            if (music) music.Hold(paused && !settings.Open);
            voice.Hold(Paused);
        }

        void UseTaps(bool on)
        {
            moveZone.SetTaps(on);
            lookZone.SetTaps(on);
            guide.Use(on);
        }

        void OnApplicationPause(bool suspended)
        {
            // Android can report a loss of focus while the game is still opening. Nothing has started yet.
            if (!suspended || !isActiveAndEnabled || !ready) return;
            if (choosing && !paused)
            {
                // Nothing moves on the explorer screen and Explore is a fresh choice, so it needs no Resume.
                // Hiding it for a moment discards a press that was held when the child left.
                picker.gameObject.SetActive(false);
                settings.Show(false);
                story.Allow(false, false);
                story.Flush();
                UpdatePanels();
                return;
            }
            // Discard any press on Resume before returning from the background.
            pausePanel.SetActive(false);
            Pause();
        }

        void OnApplicationFocus(bool focused)
        {
            if (!focused) OnApplicationPause(true);
        }
    }
}
