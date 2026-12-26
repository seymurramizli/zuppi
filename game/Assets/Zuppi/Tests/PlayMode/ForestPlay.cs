using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Zuppi.Rules;
using Zuppi.Rules.Learning;
using Zuppi.Saves;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace Zuppi.Exploration.Tests
{
    // Opens the real scene with an isolated save folder and drives it by touch.
    public abstract class ForestPlay
    {
        protected ForestWalk walk;
        protected Transform player;
        protected Camera camera;
        protected Gamepad pad;
        protected Touchscreen screen;
        protected Keyboard keyboard;
        protected string folder;
        float previousStep;
        InputSettings.EditorInputBehaviorInPlayMode previousRouting;
        InputSettings.BackgroundBehavior previousFocus;

        [UnitySetUp]
        public IEnumerator OpenForest()
        {
            previousStep = Time.captureDeltaTime;
            Time.captureDeltaTime = 1f / 30;
            // Batch mode has no focused Game view. Route synthetic pointers into the player loop.
            previousRouting = InputSystem.settings.editorInputBehaviorInPlayMode;
            previousFocus = InputSystem.settings.backgroundBehavior;
            if (Application.isEditor && Application.isBatchMode)
            {
                InputSystem.settings.editorInputBehaviorInPlayMode =
                    InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            }
            // Never read or write a real adventure.
            folder = Path.Combine(Path.GetTempPath(), "zuppi-play-" + System.Guid.NewGuid().ToString("N"));
            ForestJournal.Folder = folder;
            yield return Launch();
            Assert.That(InputSystem.actions.FindAction("Player/Move", true).enabled);
            Assert.That(GameObject.Find("Explore"), Is.Not.Null);
        }

        // Opens the scene from its save, as a relaunch does.
        protected IEnumerator Launch()
        {
            yield return SceneManager.LoadSceneAsync("Assets/Scenes/EnchantedForest.unity");
            yield return null;
            Find();
        }

        protected void Find()
        {
            walk = Object.FindAnyObjectByType<ForestWalk>();
            player = Object.FindAnyObjectByType<TrailWalker>().transform;
            camera = Camera.main;
            Assert.That(walk.enabled && !walk.Paused);
        }

        [TearDown]
        public void RestoreInput()
        {
            Time.captureDeltaTime = previousStep;
            ForestJournal.Folder = null;
            if (File.Exists(folder)) File.Delete(folder);
            if (Directory.Exists(folder)) Directory.Delete(folder, true);
            if (pad != null && pad.added) InputSystem.RemoveDevice(pad);
            if (screen != null && screen.added) InputSystem.RemoveDevice(screen);
            if (keyboard != null && keyboard.added) InputSystem.RemoveDevice(keyboard);
            screen = null;
            pad = null;
            keyboard = null;
            InputSystem.settings.editorInputBehaviorInPlayMode = previousRouting;
            InputSystem.settings.backgroundBehavior = previousFocus;
        }

        protected static void CheckLabels()
        {
            Canvas.ForceUpdateCanvases();
            var area = GameObject.Find("Safe area").GetComponent<RectTransform>();
            var corners = new Vector3[4];
            var buttons = area.GetComponentsInChildren<Button>();
            for (var i = 0; i < buttons.Length; i++)
            {
                var a = BoundsOf(buttons[i]);
                for (var j = 0; j < i; j++)
                    Assert.That(a.Overlaps(BoundsOf(buttons[j])), Is.False,
                        $"{buttons[i].name} overlaps {buttons[j].name}");
            }

            Rect BoundsOf(Button button)
            {
                button.image.rectTransform.GetWorldCorners(corners);
                return Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y);
            }

            foreach (var label in area.GetComponentsInChildren<Text>())
            {
                label.rectTransform.GetWorldCorners(corners);
                foreach (var point in corners)
                {
                    Vector2 local = area.InverseTransformPoint(point);
                    Assert.That(area.rect.Contains(local), $"{label.text} at {local} outside {area.rect}");
                }
                // Unity leaves out a whole line that is even slightly too tall.
                Assert.That(label.preferredHeight, Is.LessThanOrEqualTo(label.rectTransform.rect.height + 0.01f),
                    label.text + " is clipped");
            }
        }

        protected void StandAt(Vector3 position)
        {
            var controller = player.GetComponent<CharacterController>();
            controller.enabled = false;
            player.SetPositionAndRotation(position, Quaternion.identity);
            controller.enabled = true;
            Physics.SyncTransforms();
            camera.GetComponent<TrailCamera>().SnapTo(player);
        }

        protected Renderer Part(string name) => System.Array.Find(player.GetComponentsInChildren<Renderer>(true),
            part => part.name == name);

        protected static string Verb() => GameObject.Find("Interact").GetComponentInChildren<Text>().text;

        protected static Vector2 Center(string name)
        {
            var rect = GameObject.Find(name).GetComponentInParent<Button>().image.rectTransform;
            return RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center));
        }

        protected void Move(Vector2 direction) =>
            InputSystem.QueueStateEvent(pad, new GamepadState { leftStick = direction });

        protected void Touch(int id, TouchPhase phase, Vector2 position) =>
            InputSystem.QueueStateEvent(screen, new TouchState
            {
                touchId = id, phase = phase, position = position, pressure = 1
            });

        protected IEnumerator Tap(string name)
        {
            var button = GameObject.Find(name).GetComponentInParent<TrailButton>();
            if (button) yield return new WaitUntil(() => !button.Resting);
            yield return TapAt(Center(name));
        }

        protected IEnumerator TapAt(Vector2 position)
        {
            screen ??= InputSystem.AddDevice<Touchscreen>();
            Touch(3, TouchPhase.Began, position);
            yield return null;
            Touch(3, TouchPhase.Ended, position);
            yield return null;
            yield return null;
        }

        // Hold the stick toward a world direction while the view turns, as a child would.
        protected void Aim(Vector2 way)
        {
            way.Normalize();
            var local = Quaternion.Inverse(camera.GetComponent<TrailCamera>().Heading) * new Vector3(way.x, 0, way.y);
            Move(new Vector2(local.x, local.z));
        }

        protected static AudioSource Source(string name) =>
            GameObject.Find("Forest Walk").transform.Find("Sounds/" + name).GetComponent<AudioSource>();

        // Replaces the recordings, whichever ones the project has.
        protected static void SetLines(params AudioClip[] clips) =>
            typeof(BoardVoice).GetField("lines", BindingFlags.NonPublic | BindingFlags.Instance)
                .SetValue(Object.FindAnyObjectByType<BoardVoice>(), clips);

        protected IEnumerator OpenPlan(BridgeSession session, bool readAloud = true)
        {
            var store = new SaveStore(folder, _ => true);
            store.Load(out var save);
            save.Bridge = session.Record;
            save.Preferences.ReadAloud = readAloud;
            Assert.That(store.Save(save));
            yield return Launch();
            yield return Tap("Explore");
            yield return Tap("Answer");
        }

        protected static BridgeSession NewPlan() => new BridgeSession().Uncover().Talk().Accept().OpenBoard(
            EqualGroupsDefinition.Parse(File.ReadAllText(Path.Combine(Application.dataPath, "Zuppi", "Content", "equal-groups.json"))));

        // Accept the mission, uncover the planks and open the board.
        protected IEnumerator Accept()
        {
            yield return Visit("RiverKeeper", "Talk");
            yield return Tap("Answer");
            yield return Tap("Back");
            yield return Visit("Covered planks", "Uncover");
            yield return Tap("Back");
            yield return Visit("Work board", "Plan");
        }

        protected IEnumerator Visit(string place, string verb)
        {
            StandAt(GameObject.Find(place).transform.position - Vector3.forward * 1.8f);
            yield return null;
            yield return null;
            Assert.That(Verb(), Is.EqualTo(verb));
            yield return Tap("Interact");
            yield return Message();
        }

        // The planks show for a moment before their message.
        protected static IEnumerator Message()
        {
            var note = System.Array.Find(Object.FindObjectsByType<NotePanel>(FindObjectsSortMode.None), panel => panel.Open);
            for (var i = 0; i < 40 && note && note.Open && !GameObject.Find("Discovery"); i++) yield return null;
        }

        // A folder in place of the draft makes writes fail and leaves both slots readable.
        protected string BlockWrites()
        {
            var draft = Path.Combine(folder, "zuppi-save.tmp");
            Directory.CreateDirectory(draft);
            return draft;
        }

        protected GameSnapshot Saved()
        {
            new SaveStore(folder, _ => true).Load(out var save);
            return save;
        }

        protected static string Words(string name) => GameObject.Find(name).GetComponentInChildren<Text>().text;
        protected static Button Button(string name) => GameObject.Find(name).GetComponent<Button>();
        protected static int Planks(string name) => GameObject.Find(name).GetComponentsInChildren<Image>().Count(part => part.name == "Plank");
        protected static bool[] Outlined() => GameObject.Find("Bundles").GetComponentsInChildren<Image>()
            .Where(part => part.name == "Outline").Select(part => part.enabled).ToArray();
        protected static int Deck() => Object.FindAnyObjectByType<BridgeDeck>().transform.Cast<Transform>()
            .Count(part => part.name == "Plank" && part.gameObject.activeSelf);
    }
}
