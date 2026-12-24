using UnityEngine;
using UnityEngine.InputSystem;

namespace Zuppi.Exploration
{
    public sealed class ForestWalk : MonoBehaviour
    {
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
        [SerializeField] ForestFocus focus;
        [SerializeField] ForestSettings settings;
        [SerializeField] GameObject pausePanel;
        [SerializeField, Min(1)] float dragDegreesPerScreenHeight = 140;
        [SerializeField, Min(1)] float stickDegreesPerSecond = 110;

        InputAction move;
        InputAction look;
        InputAction interact;
        InputAction cancel;
        Camera worldCamera;
        bool reading;
        bool paused;
        bool ready;
        bool waitForRelease;
        bool choosing = true;
        Quaternion trailHeading;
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
                !focus || !focus.Ready || !settings || !settings.Ready || !worldCamera ||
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

            recenter.onClick.AddListener(Recenter);
            pause.onClick.AddListener(Pause);
            resume.onClick.AddListener(Resume);
            focus.Bind(CloseNote);
            trailHeading = player.transform.rotation;
            picker.Bind(appearance, () => ShowSettings(true), Explore);
            settings.Bind(safeArea, moveZone, picker.transform, ShowSettings);
            ready = true;
            UpdatePanels();
            FitSafeArea();
        }

        void LateUpdate()
        {
            FitSafeArea();
            var keyboard = Keyboard.current;
            if (cancel.WasPressedThisFrame())
            {
                if (settings.Open) ShowSettings(false);
                else if (paused) Resume();
                else if (reading) CloseNote();
                else Pause();
                return;
            }
            if (Paused || reading) return;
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

            if (moveZone.Movement != Vector2.zero) motion = moveZone.Movement;
            else if (keyboard?.shiftKey.isPressed == true) motion *= 0.5f;
            player.Walk(view.Heading * new Vector3(motion.x, 0, motion.y));
            view.Follow(player.transform.position);
            var opened = focus.Refresh(player.transform.position, worldCamera, out var discovery);
            companion.Follow(player.transform, worldCamera, view.Heading, discovery);
            if (opened)
            {
                reading = true;
                UpdatePanels();
            }
        }

        void Explore()
        {
            if (!choosing || Paused) return;
            choosing = false;
            player.transform.rotation = trailHeading;
            companion.StartBeside(player.transform);
            view.SnapTo(player.transform);
            UpdatePanels();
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
            settings.Show(false);
            UpdatePanels();
        }

        void Resume()
        {
            paused = false;
            UpdatePanels();
        }

        void ShowSettings(bool show)
        {
            settings.Show(show);
            UpdatePanels();
        }

        void CloseNote()
        {
            reading = false;
            UpdatePanels();
        }

        void UpdatePanels()
        {
            var walking = !Paused && !reading && !choosing;
            if (!walking)
            {
                waitForRelease = true;
                focus.Clear();
            }
            picker.gameObject.SetActive(choosing && !Paused);
            controls.SetActive(walking);
            pause.CancelPress();
            pause.gameObject.SetActive(!Paused && !choosing);
            pausePanel.SetActive(paused && !settings.Open);
            focus.ShowNote(reading && !Paused);
        }

        void OnApplicationPause(bool suspended)
        {
            if (!suspended || !isActiveAndEnabled) return;
            if (!ready)
            {
                paused = true;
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
