using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace Zuppi.Exploration.Tests
{
    public class ForestWalkTests
    {
        ForestWalk walk;
        Transform player;
        Camera camera;
        Gamepad pad;
        Touchscreen screen;
        Keyboard keyboard;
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
            yield return SceneManager.LoadSceneAsync("Assets/Scenes/EnchantedForest.unity");
            yield return null;
            walk = Object.FindAnyObjectByType<ForestWalk>();
            player = Object.FindAnyObjectByType<TrailWalker>().transform;
            camera = Camera.main;
            Assert.That(walk.enabled && !walk.Paused);
            Assert.That(InputSystem.actions.FindAction("Player/Move", true).enabled);
            Assert.That(GameObject.Find("Explore"), Is.Not.Null);
        }

        [TearDown]
        public void RestoreInput()
        {
            Time.captureDeltaTime = previousStep;
            if (pad != null && pad.added) InputSystem.RemoveDevice(pad);
            if (screen != null && screen.added) InputSystem.RemoveDevice(screen);
            if (keyboard != null && keyboard.added) InputSystem.RemoveDevice(keyboard);
            screen = null;
            pad = null;
            keyboard = null;
            InputSystem.settings.editorInputBehaviorInPlayMode = previousRouting;
            InputSystem.settings.backgroundBehavior = previousFocus;
        }

        [UnityTest]
        public IEnumerator AvatarChoicesUpdateTheSameExplorerWhoWalksTheTrail()
        {
            CheckLabels();
            var head = player.Find("Head").GetComponent<Renderer>();
            var eye = player.Find("right eye").GetComponent<Renderer>().sharedMaterial;
            var pack = player.Find("Pack").GetComponent<Renderer>().sharedMaterial;
            var tones = new HashSet<Color>();
            for (var i = 1; i <= 5; i++)
            {
                yield return Tap("Tone " + i);
                Assert.That(tones.Add(head.sharedMaterial.color), "Each tone should look different");
                foreach (var part in new[] { "left ear", "right ear", "leftArm/Hand", "rightArm/Hand" })
                    Assert.That(player.Find(part).GetComponent<Renderer>().sharedMaterial, Is.SameAs(head.sharedMaterial));
            }

            var tone = head.sharedMaterial;
            var hair = player.Find("Hair").GetComponent<Renderer>();
            var colors = new HashSet<Color>();
            foreach (var color in new[] { "Chestnut", "Midnight", "Honey", "Copper" })
            {
                yield return Tap("Hair " + color);
                Assert.That(colors.Add(hair.sharedMaterial.color));
            }

            var styles = new[] { "Puffs", "Sweep", "Bob" };
            foreach (var style in styles)
            {
                yield return Tap("Style " + style);
                foreach (var option in styles)
                    Assert.That(player.Find(option).gameObject.activeSelf, Is.EqualTo(option == style));
                foreach (var part in player.Find(style).GetComponentsInChildren<Renderer>())
                    if (part.name != "Tie") Assert.That(part.sharedMaterial.name, Is.EqualTo("Copper"));
            }

            var jacket = player.Find("Jacket").GetComponent<Renderer>();
            var coats = new HashSet<Color>();
            foreach (var name in new[] { "River", "Berry", "Iris" })
            {
                yield return Tap("Outfit " + name);
                Assert.That(coats.Add(jacket.sharedMaterial.color));
            }
            yield return Tap("Explore");
            Assert.That(GameObject.Find("Explore"), Is.Null);
            Assert.That(GameObject.Find("Stick"), Is.Not.Null);
            Assert.That(head.sharedMaterial, Is.SameAs(tone));
            Assert.That(player.Find("Bob").gameObject.activeSelf);
            Assert.That(player.Find("Hair").GetComponent<Renderer>().sharedMaterial.name, Is.EqualTo("Copper"));
            Assert.That(player.Find("right eye").GetComponent<Renderer>().sharedMaterial, Is.SameAs(eye));
            Assert.That(player.Find("Pack").GetComponent<Renderer>().sharedMaterial, Is.SameAs(pack));
            foreach (var part in new[] { "Jacket", "leftArm/Sleeve", "rightArm/Sleeve" })
                Assert.That(player.Find(part).GetComponent<Renderer>().sharedMaterial.name, Is.EqualTo("Iris"));
            Assert.That(player.Find("Scarf").GetComponent<Renderer>().sharedMaterial.name, Is.EqualTo("Gold"));
            Assert.That(Vector3.Angle(player.forward, Vector3.forward), Is.LessThan(0.1f));
        }

        [UnityTest]
        public IEnumerator PickerFitsLargeControlsAndSurvivesSettingsCancellationAndPause()
        {
            keyboard = InputSystem.AddDevice<Keyboard>();
            var start = player.position;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W));
            yield return Tap("Style Puffs");
            yield return Tap("Settings");
            yield return Tap("150%");
            yield return Tap("Large");
            yield return Tap("Done");
            var area = GameObject.Find("Safe area").GetComponent<RectTransform>();
            area.anchorMin = new Vector2(0.1f, 0.12f);
            area.anchorMax = new Vector2(0.97f, 0.98f);
            yield return null;
            CheckLabels();
            Assert.That(GameObject.Find("Stick"), Is.Null);
            Assert.That(GameObject.Find("Style Puffs").GetComponent<Outline>().enabled);
            var card = GameObject.Find("Outfit card").GetComponent<RectTransform>();
            foreach (var actor in new[] { player, Object.FindAnyObjectByType<TrailCompanion>().transform })
            {
                foreach (var part in actor.GetComponentsInChildren<Renderer>())
                {
                    var point = camera.WorldToScreenPoint(part.bounds.center);
                    Assert.That(point.z, Is.GreaterThan(0));
                    Assert.That(RectTransformUtility.RectangleContainsScreenPoint(area, point));
                    Assert.That(RectTransformUtility.RectangleContainsScreenPoint(card, point), Is.False, part.name);
                }
            }

            var explorePoint = Center("Explore");
            Touch(1, TouchPhase.Began, explorePoint);
            yield return null;
            Touch(1, TouchPhase.Moved, Center("Tone 2"));
            yield return null;
            Touch(1, TouchPhase.Ended, explorePoint);
            yield return null;
            Assert.That(GameObject.Find("Explore"), Is.Not.Null);

            Touch(1, TouchPhase.Began, explorePoint);
            yield return null;
            walk.SendMessage("OnApplicationPause", true);
            walk.SendMessage("OnApplicationPause", false);
            Assert.That(walk.Paused);
            yield return Tap("Resume");
            Touch(1, TouchPhase.Ended, explorePoint);
            yield return null;
            Assert.That(GameObject.Find("Explore"), Is.Not.Null);
            Assert.That(player.Find("Puffs").gameObject.activeSelf);
            yield return Tap("Explore");
            Assert.That(player.position, Is.EqualTo(start), "Release held input before walking");
            Assert.That(GameObject.Find("Stick"), Is.Not.Null);
        }

        [UnityTest]
        public IEnumerator CompanionLooksAtTheClearingAndYieldsTheBoardWithoutInterrupting()
        {
            yield return Tap("Explore");
            var friend = Object.FindAnyObjectByType<TrailCompanion>().transform;
            Assert.That(friend.GetComponentsInChildren<Collider>(true), Is.Empty);
            StandAt(new Vector3(-7, 0, 3.6f));
            for (var i = 0; i < 24; i++) yield return null;
            AssertFacing(new Vector3(-9, 0, 4.2f));
            Assert.That(GameObject.Find("Interact"), Is.Null);

            var board = GameObject.Find("Work board").transform;
            StandAt(board.position + new Vector3(1.1f, 0, -1.4f));
            for (var i = 0; i < 24; i++) yield return null;
            AssertFacing(board.position);
            Assert.That(friend.position.x, Is.GreaterThan(player.position.x + 0.6f));
            Assert.That(Verb(), Is.EqualTo("Look"));
            Assert.That(GameObject.Find("Discovery"), Is.Null);
            yield return Tap("Interact");
            yield return Tap("Back");
            AssertFacing(board.position);

            StandAt(Vector3.zero);
            for (var i = 0; i < 24; i++) yield return null;
            Assert.That(Vector3.Angle(friend.forward, player.forward), Is.LessThan(1));

            void AssertFacing(Vector3 target)
            {
                var toward = Vector3.ProjectOnPlane(target - friend.position, Vector3.up);
                Assert.That(Vector3.Angle(friend.forward, toward), Is.LessThan(2));
            }
        }

        [UnityTest]
        public IEnumerator CompanionChangesSidesAtAnObstacleAndRejoinsAfterSeparation()
        {
            yield return Tap("Explore");
            var friend = Object.FindAnyObjectByType<TrailCompanion>().transform;
            var obstacle = new GameObject("Shoulder blocker").AddComponent<BoxCollider>();
            obstacle.transform.position = player.position + new Vector3(-0.86f, 0.5f, 0);
            obstacle.size = new Vector3(0.5f, 1, 1);
            Physics.SyncTransforms();
            for (var i = 0; i < 24; i++) yield return null;
            Assert.That(friend.position.x, Is.GreaterThan(player.position.x + 0.6f));
            Assert.That(Physics.CheckSphere(friend.position, 0.25f), Is.False);
            Object.Destroy(obstacle.gameObject);

            yield return Tap("Pause");
            var lost = camera.transform.position - camera.transform.forward * 12;
            friend.position = lost;
            yield return null;
            Assert.That(friend.position, Is.EqualTo(lost));
            yield return Tap("Resume");
            Assert.That(Vector3.Distance(friend.position, player.position), Is.LessThan(1.5f));
            for (var i = 0; i < 24; i++) yield return null;
            var point = camera.WorldToViewportPoint(friend.position);
            Assert.That(point.z, Is.GreaterThan(0));
            Assert.That(point.x, Is.InRange(0.05f, 0.95f));
            Assert.That(point.y, Is.InRange(0.05f, 0.95f));
            Assert.That(Mathf.Abs(friend.position.x - player.position.x), Is.GreaterThan(0.6f));
        }

        [UnityTest]
        public IEnumerator WalkBothBranchesAndStopBeforeTheGap()
        {
            yield return Tap("Explore");
            yield return WalkRoute();
        }

        [UnityTest]
        public IEnumerator WalkBothBranchesWithLargeControlsAndReducedEffects()
        {
            yield return Tap("Explore");
            yield return Tap("Settings");
            yield return Tap("150%");
            yield return Tap("Large");
            yield return Tap("Reduced");
            yield return Tap("Done");
            yield return WalkRoute();
        }

        IEnumerator WalkRoute()
        {
            var friend = Object.FindAnyObjectByType<TrailCompanion>().transform;
            pad = InputSystem.AddDevice<Gamepad>();
            foreach (var target in new Vector2[]
            {
                new(0, -2), new(-3.45f, -0.6f), new(-7, 3), new(-7, 6.3f),
                new(-5.15f, 8.7f), new(0, 9.6f), new(1.6f, 7), new(1.6f, 3),
                new(0, -2), new(0, 11.8f)
            })
            {
                for (var frame = 0; frame < 180; frame++)
                {
                    var offset = target - new Vector2(player.position.x, player.position.z);
                    if (offset.magnitude < 0.24f) break;
                    var previous = friend.position;
                    Move(offset.normalized);
                    yield return null;
                    var gap = friend.position - player.position;
                    Assert.That(gap.magnitude, Is.LessThan(1.5f), "Zuppi fell behind");
                    Assert.That(Vector3.Distance(previous, friend.position), Is.LessThan(0.32f),
                        "Zuppi jumped between shoulders at 30 FPS");
                    if (Mathf.Abs(gap.x) < 0.5f)
                        Assert.That(gap.z, Is.Positive, "Zuppi crossed in front of the backpack");
                }
                Assert.That(Vector3.Distance(player.position, new Vector3(target.x, 0, target.y)),
                    Is.LessThan(0.3f), $"Blocked on the way to {target} at {player.position}");
            }

            Move(Vector2.up);
            for (var frame = 0; frame < 30; frame++) yield return null;
            Assert.That(player.position.z, Is.InRange(12f, 12.75f));
            Assert.That(player.position.y, Is.EqualTo(0).Within(0.04f));
        }

        [UnityTest]
        public IEnumerator SimultaneousDragsCancelOnPauseAndRequireFreshContact()
        {
            yield return Tap("Explore");
            var left = new Vector2(Screen.width * 0.2f, Screen.height * 0.3f);
            var right = new Vector2(Screen.width * 0.65f, Screen.height * 0.55f);
            var start = player.position;
            var heading = camera.transform.rotation;
            Touch(1, TouchPhase.Began, left);
            Touch(2, TouchPhase.Began, right);
            yield return null;
            left += Vector2.up * Screen.height * 0.15f;
            right += Vector2.right * Screen.height * 0.14f;
            Touch(1, TouchPhase.Moved, left);
            Touch(2, TouchPhase.Moved, right);
            yield return null;
            yield return null;
            Assert.That(Vector3.Distance(start, player.position), Is.GreaterThan(0.05f));
            Assert.That(Quaternion.Angle(heading, camera.transform.rotation), Is.GreaterThan(5));

            // Lift the camera thumb to tap Pause, keeping the movement thumb down.
            Touch(2, TouchPhase.Ended, right);
            yield return null;
            yield return Tap("Pause");
            Assert.That(walk.Paused);
            var stopped = player.position;
            yield return Tap("Resume");
            Assert.That(walk.Paused, Is.False);
            Touch(1, TouchPhase.Moved, left + Vector2.up * 20);
            yield return null;
            yield return null;
            Assert.That(player.position, Is.EqualTo(stopped));
            Touch(1, TouchPhase.Ended, left);
            yield return null;
            Touch(1, TouchPhase.Began, left);
            yield return null;
            Touch(1, TouchPhase.Moved, left + Vector2.up * Screen.height * 0.14f);
            yield return null;
            yield return null;
            Assert.That(player.position, Is.Not.EqualTo(stopped));
            Touch(1, TouchPhase.Canceled, left);
            yield return null;
            yield return null;
            var canceled = player.position;
            yield return null;
            Assert.That(player.position, Is.EqualTo(canceled));
        }

        [UnityTest]
        public IEnumerator WalkRunAndReleaseKeysAfterFocusLoss()
        {
            yield return Tap("Explore");
            keyboard = InputSystem.AddDevice<Keyboard>();
            var start = player.position.z;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W, Key.LeftShift));
            for (var i = 0; i < 6; i++) yield return null;
            var walking = player.position.z - start;
            var beforeRun = player.position.z;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W));
            for (var i = 0; i < 6; i++) yield return null;
            Assert.That(walking, Is.GreaterThan(0.1f));
            Assert.That(player.position.z - beforeRun, Is.GreaterThan(walking * 1.5f));

            walk.SendMessage("OnApplicationFocus", false);
            walk.SendMessage("OnApplicationFocus", true);
            Assert.That(walk.Paused);
            var stopped = player.position;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W, Key.Escape));
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W));
            yield return null;
            yield return null;
            Assert.That(walk.Paused, Is.False);
            Assert.That(player.position, Is.EqualTo(stopped));
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.UpArrow));
            yield return null;
            yield return null;
            Assert.That(player.position.z, Is.GreaterThan(stopped.z));
        }

        [UnityTest]
        public IEnumerator CameraShortensAtATreeAndRecoversAfterTurning()
        {
            yield return Tap("Explore");
            var rig = camera.GetComponent<TrailCamera>();
            StandAt(new Vector3(-3.57f, 0, 4.52f));
            Assert.That(camera.transform.position.z, Is.InRange(4.2f, 4.52f));
            Assert.That(camera.transform.position.y, Is.GreaterThan(2f), "Camera intersects the avatar");
            Assert.That(Physics.CheckSphere(camera.transform.position, 0.08f), Is.False);
            rig.Turn(-90);
            for (var i = 0; i < 30; i++) yield return null;
            Assert.That(Vector3.Distance(camera.transform.position, player.position), Is.GreaterThan(4));
            yield return Tap("Recenter");
            for (var i = 0; i < 23; i++) yield return null;
            Assert.That(Quaternion.Angle(rig.Heading, player.rotation), Is.LessThan(0.1f));
        }

        [UnityTest]
        public IEnumerator FocusUsesSeparateEntryAndExitDistancesAndRequiresSight()
        {
            yield return Tap("Explore");
            var keeper = GameObject.Find("RiverKeeper").transform;
            StandAt(keeper.position - Vector3.forward * 2.01f);
            yield return null;
            Assert.That(GameObject.Find("Interact"), Is.Null);

            StandAt(keeper.position - Vector3.forward * 1.99f);
            yield return null;
            Assert.That(Verb(), Is.EqualTo("Talk"));
            Assert.That(GameObject.Find("Focus frame"), Is.Not.Null);

            StandAt(keeper.position - Vector3.forward * 2.49f);
            yield return null;
            Assert.That(Verb(), Is.EqualTo("Talk"));
            StandAt(keeper.position - Vector3.forward * 2.51f);
            yield return null;
            Assert.That(GameObject.Find("Interact"), Is.Null);
            Assert.That(GameObject.Find("Focus frame"), Is.Null);

            StandAt(keeper.position - Vector3.forward * 1.8f);
            var wall = new GameObject("Sight blocker").AddComponent<BoxCollider>();
            wall.transform.position = keeper.position - Vector3.forward * 0.95f + Vector3.up;
            wall.size = new Vector3(1, 2, 0.1f);
            Physics.SyncTransforms();
            yield return null;
            Assert.That(GameObject.Find("Interact"), Is.Null);
            Object.Destroy(wall.gameObject);
            yield return null;
            yield return null;
            Assert.That(Verb(), Is.EqualTo("Talk"));
        }

        [UnityTest]
        public IEnumerator FocusStaysWithTheFirstChoiceUntilItLeavesReach()
        {
            yield return Tap("Explore");
            // Force an overlap that the normal forest layout avoids.
            pad = InputSystem.AddDevice<Gamepad>();
            var start = player.position;
            GameObject.Find("RiverKeeper").transform.position = start + new Vector3(0.9f, 0, 1.5f);
            GameObject.Find("Work board").transform.position = start + new Vector3(-1.1f, 0, 1.1f);
            Physics.SyncTransforms();
            yield return null;
            Assert.That(Verb(), Is.EqualTo("Look"));
            StandAt(start + Vector3.right * 0.6f);
            yield return null;
            Assert.That(Verb(), Is.EqualTo("Look"), "A closer keeper must not steal a held action");
            StandAt(start + Vector3.right * 1.5f);
            yield return null;
            Assert.That(Verb(), Is.EqualTo("Talk"));
            InputSystem.QueueStateEvent(pad, new GamepadState(GamepadButton.North));
            yield return null;
            yield return null;
            Assert.That(GameObject.Find("Speaker").GetComponent<Text>().text, Is.EqualTo("River keeper"));
            InputSystem.QueueStateEvent(pad, new GamepadState(GamepadButton.East));
            yield return null;
            yield return null;
            Assert.That(GameObject.Find("Discovery"), Is.Null);
        }

        [UnityTest]
        public IEnumerator ACancelledOrStalePressCannotOpenADiscovery()
        {
            yield return Tap("Explore");
            var keeper = GameObject.Find("RiverKeeper").transform;
            StandAt(keeper.position - Vector3.forward * 1.8f);
            yield return null;
            var button = Center("Interact");
            Touch(1, TouchPhase.Began, button);
            yield return null;
            Touch(1, TouchPhase.Moved, new Vector2(Screen.width, Screen.height) * 0.5f);
            yield return null;
            Touch(1, TouchPhase.Moved, button);
            yield return null;
            Touch(1, TouchPhase.Ended, button);
            yield return null;
            Assert.That(GameObject.Find("Discovery"), Is.Null);

            Touch(1, TouchPhase.Began, button);
            yield return null;
            Touch(1, TouchPhase.Canceled, button);
            yield return null;
            Assert.That(GameObject.Find("Discovery"), Is.Null);

            Touch(1, TouchPhase.Began, button);
            yield return null;
            yield return Tap("Pause");
            yield return Tap("Resume");
            Touch(1, TouchPhase.Ended, button);
            yield return null;
            Assert.That(GameObject.Find("Discovery"), Is.Null);

            Touch(1, TouchPhase.Began, button);
            yield return null;
            StandAt(GameObject.Find("Work board").transform.position - Vector3.forward * 1.8f);
            yield return null;
            Assert.That(Verb(), Is.EqualTo("Look"));
            Touch(1, TouchPhase.Ended, button);
            yield return null;
            Assert.That(GameObject.Find("Discovery"), Is.Null);
            yield return Tap("Interact");
            Assert.That(GameObject.Find("Speaker").GetComponent<Text>().text, Is.EqualTo("Work board"));
        }

        [UnityTest]
        public IEnumerator ReadingStopsBothDragsAndSurvivesPause()
        {
            yield return Tap("Explore");
            StandAt(GameObject.Find("RiverKeeper").transform.position - Vector3.forward * 1.9f);
            yield return null;
            var left = new Vector2(Screen.width * 0.2f, Screen.height * 0.3f);
            var right = new Vector2(Screen.width * 0.6f, Screen.height * 0.55f);
            Touch(1, TouchPhase.Began, left);
            Touch(2, TouchPhase.Began, right);
            yield return null;
            left += Vector2.up * Screen.height * 0.1f;
            right += Vector2.right * Screen.height * 0.06f;
            Touch(1, TouchPhase.Moved, left);
            Touch(2, TouchPhase.Moved, right);
            yield return null;
            yield return Tap("Interact");
            var stopped = player.position;
            var facing = camera.transform.rotation;
            Assert.That(GameObject.Find("Speaker").GetComponent<Text>().text, Is.EqualTo("River keeper"));
            Assert.That(GameObject.Find("Interact"), Is.Null);
            // Use the camera thumb for Pause. Double-tapping with a third finger
            // is reserved by the Unity rendering debugger in development.
            Touch(2, TouchPhase.Ended, right);
            yield return null;
            yield return Tap("Pause");
            Assert.That(GameObject.Find("Discovery"), Is.Null);
            yield return Tap("Resume");
            Assert.That(GameObject.Find("Discovery"), Is.Not.Null);
            yield return Tap("Back");
            Touch(1, TouchPhase.Moved, left + Vector2.up * 20);
            yield return null;
            yield return null;
            Assert.That(player.position, Is.EqualTo(stopped));
            Assert.That(camera.transform.rotation, Is.EqualTo(facing));
            Assert.That(Verb(), Is.EqualTo("Talk"));
        }

        [UnityTest]
        public IEnumerator SettingsRespectPauseAndApplyToEveryDiscovery()
        {
            yield return Tap("Explore");
            var stick = GameObject.Find("Stick").transform;
            var start = player.position;
            var pause = GameObject.Find("Pause").GetComponentInParent<Button>().image.rectTransform;
            var original = pause.rect.size;
            yield return Tap("Settings");
            Assert.That(walk.Paused);
            yield return Tap("125%");
            yield return Tap("150%");
            yield return Tap("Large");
            yield return Tap("Slow");
            yield return Tap("Reduced");
            CheckLabels();
            Assert.That(GameObject.Find("Heading").GetComponent<Text>().fontSize, Is.EqualTo(63));
            Assert.That(walk.GetComponent<ForestSettings>().Sensitivity, Is.LessThan(1));
            Assert.That(GameObject.Find("Ripple").GetComponent<Renderer>().enabled, Is.False);
            yield return Tap("Done");
            Assert.That(walk.Paused, Is.False);
            Assert.That(player.position, Is.EqualTo(start));
            Assert.That(stick.localScale.x, Is.GreaterThan(1));
            Assert.That(pause.rect.height, Is.GreaterThan(original.y));

            yield return Tap("Pause");
            yield return Tap("Settings");
            yield return Tap("Done");
            Assert.That(walk.Paused);
            CheckLabels();
            yield return Tap("Resume");

            keyboard = InputSystem.AddDevice<Keyboard>();
            foreach (var name in new[] { "Covered planks", "Work board", "RiverKeeper" })
            {
                StandAt(GameObject.Find(name).transform.position - Vector3.forward * 1.8f);
                yield return null;
                CheckLabels();
                Assert.That(Verb(), Is.EqualTo(name == "RiverKeeper" ? "Talk" : "Look"));
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.E));
                yield return null;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return null;
                Assert.That(GameObject.Find("Discovery"), Is.Not.Null);
                CheckLabels();
                yield return Tap("Back");
            }

            yield return Tap("Settings");
            yield return Tap("Full");
            yield return Tap("Standard");
            yield return Tap("100%");
            yield return Tap("Done");
            Assert.That(GameObject.Find("Ripple").GetComponent<Renderer>().enabled);
            Assert.That(stick.localScale, Is.EqualTo(Vector3.one));
            Assert.That(pause.rect.size, Is.EqualTo(original));
        }

        [UnityTest]
        public IEnumerator InsetScreenFitsLargeControlsAndSuspensionRequiresAFreshResume()
        {
            yield return Tap("Explore");
            var area = GameObject.Find("Safe area").GetComponent<RectTransform>();
            yield return Tap("Settings");
            yield return Tap("150%");
            yield return Tap("Large");
            var bottom = new Vector2(0.03f, 0.12f);
            var top = new Vector2(0.89f, 0.98f);
            area.anchorMin = bottom;
            area.anchorMax = top;
            yield return null;
            CheckLabels();
            area.anchorMin = Vector2.one - top;
            area.anchorMax = Vector2.one - bottom;
            yield return null;
            CheckLabels();

            walk.SendMessage("OnApplicationFocus", false);
            walk.SendMessage("OnApplicationFocus", true);
            yield return null;
            Assert.That(walk.Paused);
            var point = Center("Resume");
            Touch(1, TouchPhase.Began, point);
            yield return null;
            walk.SendMessage("OnApplicationPause", true);
            walk.SendMessage("OnApplicationPause", false);
            Touch(1, TouchPhase.Ended, point);
            yield return null;
            Assert.That(walk.Paused);
            yield return Tap("Resume");
            Assert.That(walk.Paused, Is.False);
            StandAt(GameObject.Find("RiverKeeper").transform.position - Vector3.forward * 1.8f);
            yield return null;
            CheckLabels();
            yield return Tap("Interact");
            CheckLabels();
        }

        static void CheckLabels()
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
                Assert.That(label.preferredHeight, Is.LessThanOrEqualTo(label.rectTransform.rect.height + 1),
                    label.text + " is clipped");
            }
        }

        void StandAt(Vector3 position)
        {
            var controller = player.GetComponent<CharacterController>();
            controller.enabled = false;
            player.SetPositionAndRotation(position, Quaternion.identity);
            controller.enabled = true;
            Physics.SyncTransforms();
            camera.GetComponent<TrailCamera>().SnapTo(player);
        }

        static string Verb() => GameObject.Find("Interact").GetComponentInChildren<Text>().text;

        static Vector2 Center(string name)
        {
            var rect = GameObject.Find(name).GetComponentInParent<Button>().image.rectTransform;
            return RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center));
        }

        void Move(Vector2 direction) =>
            InputSystem.QueueStateEvent(pad, new GamepadState { leftStick = direction });

        void Touch(int id, TouchPhase phase, Vector2 position) =>
            InputSystem.QueueStateEvent(screen, new TouchState
            {
                touchId = id, phase = phase, position = position, pressure = 1
            });

        IEnumerator Tap(string name)
        {
            screen ??= InputSystem.AddDevice<Touchscreen>();
            var position = Center(name);
            Touch(3, TouchPhase.Began, position);
            yield return null;
            Touch(3, TouchPhase.Ended, position);
            yield return null;
            yield return null;
        }
    }
}
