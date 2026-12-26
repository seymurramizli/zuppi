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
    public class ForestWalkTests : ForestPlay
    {
        [UnityTest]
        public IEnumerator AvatarChoicesUpdateTheSameExplorerWhoWalksTheTrail()
        {
            CheckLabels();
            var skin = Part("Skin");
            var eyes = Part("Eyes").sharedMaterial;
            var trail = Part("Trail").sharedMaterial;
            var tones = new HashSet<Color>();
            for (var i = 1; i <= 5; i++)
            {
                yield return Tap("Tone " + i);
                Assert.That(tones.Add(skin.sharedMaterial.color), "Each tone should look different");
            }

            var tone = skin.sharedMaterial;
            var colors = new HashSet<Color>();
            foreach (var color in new[] { "Chestnut", "Midnight", "Honey", "Copper" })
            {
                yield return Tap("Hair " + color);
                Assert.That(colors.Add(Part("Bun").sharedMaterial.color));
            }

            var styles = new[] { "Puffs", "Bun", "Curls" };
            foreach (var style in styles)
            {
                yield return Tap("Style " + style);
                foreach (var mesh in styles)
                {
                    Assert.That(Part(mesh).gameObject.activeSelf, Is.EqualTo(mesh == style));
                    Assert.That(Part(mesh).sharedMaterial.name, Is.EqualTo("Hair Copper"));
                }
            }

            var jacket = Part("Jacket");
            var coats = new HashSet<Color>();
            foreach (var name in new[] { "River", "Berry", "Honey" })
            {
                yield return Tap("Outfit " + name);
                Assert.That(coats.Add(jacket.sharedMaterial.color));
            }
            yield return Tap("Explore");
            Assert.That(GameObject.Find("Explore"), Is.Null);
            Assert.That(GameObject.Find("Stick"), Is.Not.Null);
            Assert.That(skin.sharedMaterial, Is.SameAs(tone));
            Assert.That(Part("Curls").gameObject.activeSelf);
            Assert.That(Part("Curls").sharedMaterial.name, Is.EqualTo("Hair Copper"));
            Assert.That(Part("Eyes").sharedMaterial, Is.SameAs(eyes));
            Assert.That(Part("Trail").sharedMaterial, Is.SameAs(trail));
            Assert.That(jacket.sharedMaterial.name, Is.EqualTo("Coat Honey"));
            Assert.That(Part("Scarf").sharedMaterial.name, Is.EqualTo("Scarf Honey"));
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
            Assert.That(walk.Paused, Is.False, "There is nothing to resume on the explorer screen");
            yield return null;
            Touch(1, TouchPhase.Ended, explorePoint);
            yield return null;
            Assert.That(GameObject.Find("Explore"), Is.Not.Null);
            Assert.That(Part("Puffs").gameObject.activeSelf);
            yield return Tap("Explore");
            Assert.That(player.position, Is.EqualTo(start), "Release held input before walking");
            Assert.That(GameObject.Find("Stick"), Is.Not.Null);
        }

        [UnityTest]
        public IEnumerator LosingFocusWhileOpeningStillShowsTheExplorerScreen()
        {
            void Leave(Scene scene, LoadSceneMode mode) => Object.FindAnyObjectByType<ForestWalk>().SendMessage("OnApplicationFocus", false);
            SceneManager.sceneLoaded += Leave;
            yield return Launch();
            SceneManager.sceneLoaded -= Leave;
            Assert.That(GameObject.Find("Explore"), Is.Not.Null);
            // The same signal can also arrive just after the first frame.
            walk.SendMessage("OnApplicationFocus", false);
            walk.SendMessage("OnApplicationPause", true);
            yield return null;
            Assert.That(walk.Paused, Is.False);
            Assert.That(GameObject.Find("Paused"), Is.Null);
            yield return Tap("Settings");
            walk.SendMessage("OnApplicationPause", true);
            yield return null;
            Assert.That(GameObject.Find("Explore"), Is.Not.Null, "Leaving from Settings returns to the explorer screen");
            yield return Tap("Explore");
            Assert.That(GameObject.Find("Stick"), Is.Not.Null);
            walk.SendMessage("OnApplicationPause", true);
            yield return null;
            Assert.That(walk.Paused, "Leaving mid-walk still pauses");
        }

        [UnityTest]
        public IEnumerator ASimpleScreenKeepsOnlyWhatIsNeededAndSurvivesARelaunch()
        {
            yield return Tap("Settings");
            foreach (var choice in new[] { "150%", "Large", "Simple screen" }) yield return Tap(choice);
            CheckLabels();
            yield return Tap("Done");
            yield return Tap("Explore");
            Check(true);
            yield return Visit("RiverKeeper", "Talk");
            yield return Tap("Answer");
            yield return Tap("Back");
            Assert.That(GameObject.Find("Goal"), Is.Not.Null);
            Assert.That(Verb(), Is.EqualTo("Talk"));
            Assert.That(GameObject.Find("Focus frame"), Is.Not.Null);
            CheckLabels();

            // Zuppi looks ahead at the ferns' clearing instead of pointing them out.
            StandAt(new Vector3(-7, 0, 3.6f));
            for (var i = 0; i < 24; i++) yield return null;
            var friend = Object.FindAnyObjectByType<TrailCompanion>().transform;
            Assert.That(Vector3.Angle(friend.forward, player.forward), Is.LessThan(5));

            yield return Launch();
            yield return Tap("Explore");
            Check(true);
            yield return Tap("Pause");
            yield return Tap("Settings");
            yield return Tap("Reduced");
            yield return Tap("Standard screen");
            yield return Tap("Done");
            yield return Tap("Resume");
            Assert.That(GameObject.Find("Recenter"), Is.Not.Null);
            Assert.That(GameObject.Find("Ripple").GetComponent<Renderer>().enabled, Is.False, "Reduced effects stay reduced");
            yield return Tap("Settings");
            yield return Tap("Full");
            yield return Tap("Done");
            Check(false);

            void Check(bool simple)
            {
                Assert.That(GameObject.Find("Exploration/Recenter"), simple ? Is.Null : Is.Not.Null);
                Assert.That(GameObject.Find("Exploration/Settings"), simple ? Is.Null : Is.Not.Null);
                Assert.That(GameObject.Find("Pause"), Is.Not.Null);
                Assert.That(GameObject.Find("Stick"), Is.Not.Null);
                Assert.That(GameObject.Find("Ripple").GetComponent<Renderer>().enabled, Is.EqualTo(!simple));
                Assert.That(Shader.GetGlobalFloat("_ForestStill"), Is.EqualTo(simple ? 1 : 0));
                Assert.That(GameObject.Find("RiverKeeper").GetComponentInChildren<Animator>().speed, Is.EqualTo(simple ? 0 : 1));
            }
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
            var rig = camera.GetComponent<TrailCamera>();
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
                    Aim(offset);
                    yield return null;
                    var gap = Quaternion.Inverse(rig.View) * (friend.position - player.position);
                    Assert.That(gap.magnitude, Is.LessThan(1.5f), "Zuppi fell behind");
                    Assert.That(Vector3.Distance(previous, friend.position), Is.LessThan(0.32f),
                        "Zuppi jumped between shoulders at 30 FPS");
                    if (Mathf.Abs(gap.x) < 0.5f)
                        Assert.That(gap.z, Is.Positive, "Zuppi crossed in front of the backpack");
                }
                Assert.That(Vector3.Distance(player.position, new Vector3(target.x, 0, target.y)),
                    Is.LessThan(0.3f), $"Blocked on the way to {target} at {player.position}");
            }

            for (var frame = 0; frame < 30; frame++)
            {
                Aim(Vector2.up);
                yield return null;
            }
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
            for (var i = 0; i < 30; i++) yield return null;
            Assert.That(Quaternion.Angle(rig.View, player.rotation), Is.LessThan(0.1f));
        }

        [UnityTest]
        public IEnumerator PullingBackTurnsTheWorldAroundAndKeepsWalkingStraight()
        {
            yield return Tap("Explore");
            var rig = camera.GetComponent<TrailCamera>();
            pad = InputSystem.AddDevice<Gamepad>();
            StandAt(new Vector3(0, 0, 9));
            Move(Vector2.down);
            var last = player.position.z;
            var view = rig.View;
            for (var i = 0; i < 48; i++)
            {
                yield return null;
                Assert.That(player.position.z, Is.LessThanOrEqualTo(last + 0.001f), "Turned back again");
                Assert.That(Quaternion.Angle(view, rig.View), Is.LessThan(8), "The view jumped");
                last = player.position.z;
                view = rig.View;
            }
            Assert.That(last, Is.LessThan(5));
            Assert.That(player.position.x, Is.EqualTo(0).Within(0.1f));
            Assert.That(Vector3.Angle(player.forward, Vector3.back), Is.LessThan(1));
            Assert.That(Quaternion.Angle(rig.View, player.rotation), Is.LessThan(1), "View is not behind the explorer");

            // Right on the stick is right on the screen, before and after letting go.
            Move(new Vector2(0.4f, -0.9f));
            for (var i = 0; i < 6; i++) yield return null;
            Assert.That(player.position.x, Is.LessThan(-0.05f));
            Move(Vector2.zero);
            yield return null;
            yield return null;
            var ahead = rig.Heading * Vector3.forward;
            Move(Vector2.up);
            for (var i = 0; i < 12; i++) yield return null;
            Assert.That(Vector3.Angle(player.forward, ahead), Is.LessThan(1));
        }

        [UnityTest]
        public IEnumerator SteeringTurnsTheViewUntilADragTakesOver()
        {
            yield return Tap("Explore");
            var rig = camera.GetComponent<TrailCamera>();
            pad = InputSystem.AddDevice<Gamepad>();
            var before = rig.View;
            Move(Vector2.right);
            for (var i = 0; i < 15; i++) yield return null;
            Assert.That(Vector3.SignedAngle(before * Vector3.forward, rig.View * Vector3.forward, Vector3.up),
                Is.InRange(25, 60));

            rig.Turn(-20);
            var chosen = rig.View;
            for (var i = 0; i < 15; i++) yield return null;
            Assert.That(Quaternion.Angle(chosen, rig.View), Is.LessThan(0.1f));
            for (var i = 0; i < 40; i++) yield return null;
            Assert.That(Quaternion.Angle(chosen, rig.View), Is.GreaterThan(5));

            Move(Vector2.zero);
            yield return null;
            yield return null;
            var resting = rig.View;
            for (var i = 0; i < 30; i++) yield return null;
            Assert.That(Quaternion.Angle(resting, rig.View), Is.LessThan(0.1f), "The view drifts at rest");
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
            yield return Tap("Reduced");
            CheckLabels();
            Assert.That(Button("Display tab").GetComponentInChildren<Text>().fontSize, Is.EqualTo(39));
            yield return Tap("Walking tab");
            yield return Tap("Slow");
            CheckLabels();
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
                Assert.That(Verb(), Is.EqualTo(name == "RiverKeeper" ? "Talk" : name == "Work board" ? "Look" : "Uncover"));
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.E));
                yield return null;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return null;
                yield return Message();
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
            CheckShade("Forest settings");
            area.anchorMin = Vector2.one - top;
            area.anchorMax = Vector2.one - bottom;
            yield return null;
            CheckLabels();

            walk.SendMessage("OnApplicationFocus", false);
            walk.SendMessage("OnApplicationFocus", true);
            yield return null;
            Assert.That(walk.Paused);
            CheckShade("Paused");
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

            // The dimming reaches the edges of the screen, not only the safe area.
            void CheckShade(string screenName)
            {
                var corners = new Vector3[4];
                ((RectTransform)GameObject.Find("Safe area/" + screenName).transform.Find("Shade")).GetWorldCorners(corners);
                Assert.That(corners[0].x, Is.LessThanOrEqualTo(0));
                Assert.That(corners[0].y, Is.LessThanOrEqualTo(0));
                Assert.That(corners[2].x, Is.GreaterThanOrEqualTo(Screen.width));
                Assert.That(corners[2].y, Is.GreaterThanOrEqualTo(Screen.height));
            }
        }
    }
}
