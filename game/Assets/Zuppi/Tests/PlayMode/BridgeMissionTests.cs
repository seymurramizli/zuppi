using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Zuppi.Rules.Learning;
using Zuppi.Saves;

namespace Zuppi.Exploration.Tests
{
    public class BridgeMissionTests : ForestPlay
    {
        // Every cue has to work without sound, movement or extra buttons.
        [UnityTest]
        public IEnumerator TheMissionCanBeFinishedInSilenceWithReducedEffectsAndASimpleScreen()
        {
            var store = new SaveStore(folder, _ => true);
            store.Load(out var save);
            save.Preferences.MusicVolume = save.Preferences.EffectsVolume = save.Preferences.VoiceVolume = 0;
            save.Preferences.ReducedEffects = save.Preferences.SimpleScreen = true;
            Assert.That(store.Save(save));
            yield return Launch();
            yield return Tap("Explore");
            yield return Accept();
            yield return Tap("Plan 1");
            yield return Tap("Hint");
            Assert.That(Outlined(), Is.EqualTo(new[] { true, false }));
            yield return Tap("Leave");
            Assert.That(GameObject.Find("Goal"), Is.Not.Null);
            yield return Visit("Work board", "Continue");
            Assert.That(Words("Cue"), Is.EqualTo("This bundle has three planks."));
            yield return Tap("Show me");
            Assert.That(Words("Question"), Is.EqualTo("3 + 3 = 6"));
            yield return Tap("Build");
            Assert.That(Object.FindAnyObjectByType<BridgeDeck>().Settled, "The finished deck appears at once");
            Assert.That(Deck(), Is.EqualTo(6));
            Assert.That(Saved().Bridge.OwnedRewardId, Is.EqualTo("patch.bridge"));
            yield return Tap("Back");
            pad = InputSystem.AddDevice<Gamepad>();
            Move(Vector2.up);
            for (var i = 0; i < 90; i++) yield return null;
            Assert.That(player.position.z, Is.GreaterThan(17), "Walks across");
        }

        [UnityTest]
        public IEnumerator UncoveredPlanksShowBeforeTheirMessage()
        {
            yield return Tap("Explore");
            StandAt(GameObject.Find("Covered planks").transform.position - Vector3.forward * 1.8f);
            yield return null;
            yield return null;
            yield return Tap("Interact");
            Assert.That(GameObject.Find("PlankCover"), Is.Null);
            Assert.That(Saved().Bridge.FoundStack, "Saved before the wait");
            Assert.That(GameObject.Find("Discovery"), Is.Null, "Nothing covers the planks yet");
            Assert.That(GameObject.Find("Interact"), Is.Null, "A second tap has nothing to press");

            // Pausing holds the wait, and the message still comes.
            yield return Tap("Pause");
            for (var i = 0; i < 45; i++) yield return null;
            Assert.That(GameObject.Find("Discovery"), Is.Null);
            yield return Tap("Resume");
            Assert.That(GameObject.Find("Discovery"), Is.Null);
            for (var i = 0; i < 30; i++) yield return null;
            Assert.That(Words("Observation"), Is.EqualTo("The keeper might need these."));
            yield return Tap("Back");

            // Looking again has nothing new to show, so the message comes at once.
            yield return Tap("Interact");
            Assert.That(GameObject.Find("Discovery"), Is.Not.Null);
        }

        [UnityTest]
        public IEnumerator PlanksFirstThenRetryBuildCrossAndKeepOnePatch()
        {
            yield return Tap("Explore");
            Assert.That(GameObject.Find("Goal"), Is.Null, "Exploring needs no mission");
            Assert.That(GameObject.Find("PlankCover"), Is.Not.Null);
            yield return Visit("Covered planks", "Uncover");
            Assert.That(Words("Observation"), Is.EqualTo("The keeper might need these."));
            Assert.That(GameObject.Find("PlankCover"), Is.Null);
            yield return Tap("Back");
            Assert.That(GameObject.Find("Goal"), Is.Null);

            yield return Visit("RiverKeeper", "Talk");
            yield return Tap("Back");
            Assert.That(GameObject.Find("Goal"), Is.Null, "Later leaves the mission alone");
            yield return Visit("RiverKeeper", "Talk");
            yield return Tap("Answer");
            yield return Tap("Back");
            Assert.That(GameObject.Find("Goal").GetComponentInChildren<Text>().text, Does.StartWith("Plan the bridge"));

            yield return Visit("Work board", "Plan");
            Assert.That(GameObject.Find("Stick"), Is.Null);
            CheckLabels();
            yield return Tap("Plan 2");
            yield return Tap("Change plan");
            yield return Tap("Plan 1");
            Assert.That(Planks("Bundles"), Is.EqualTo(6));
            Assert.That(Button("Check").interactable, Is.False);
            yield return Tap("Answer 3");
            yield return Tap("Check");
            Assert.That(Words("Cue"), Is.EqualTo("Keep counting from one bundle to the next."));
            Assert.That(Outlined(), Is.EqualTo(new[] { false, true }));
            Assert.That(Button("Check").interactable, Is.False);
            yield return Tap("Hint");
            yield return Tap("Answer 2");
            yield return Tap("Leave");
            Assert.That(GameObject.Find("Stick"), Is.Not.Null);
            yield return Visit("Work board", "Continue");
            Assert.That(GameObject.Find("Answer 2").GetComponent<Outline>().enabled, "The chosen answer waits");
            yield return Tap("Check");
            Assert.That(Words("Question"), Is.EqualTo("3 + 3 = 6"));
            Assert.That(GameObject.Find("Hint"), Is.Null);
            CheckLabels();
            Assert.That(Deck(), Is.Zero);
            yield return Tap("Build");
            Assert.That(Words("Observation"), Does.StartWith("We can cross again!"));
            Assert.That(GameObject.Find("Reward"), Is.Not.Null);
            CheckLabels();
            Assert.That(Deck(), Is.EqualTo(6));
            Assert.That(Part("Bridge patch").gameObject.activeSelf);
            yield return Tap("Back");
            Assert.That(Words("Goal"), Is.EqualTo("Look in the basket across the bridge."), "There is somewhere to go next");

            yield return Cross();

            yield return Visit("Work board", "Look");
            Assert.That(Words("Observation"), Is.EqualTo("2 bundles of 3. 3 + 3 = 6"));
            yield return Tap("Back");
            yield return Visit("RiverKeeper", "Talk");
            Assert.That(GameObject.Find("Answer"), Is.Null, "The finished mission is not offered again");
            yield return Tap("Back");

            yield return Launch();
            Assert.That(Deck(), Is.EqualTo(6));
            Assert.That(Object.FindAnyObjectByType<BridgeDeck>().Settled);
            Assert.That(Part("Bridge patch").gameObject.activeSelf);
            Assert.That(Words("Explore"), Is.EqualTo("Continue"));
            yield return Tap("Explore");
            yield return Cross();
        }

        [UnityTest]
        public IEnumerator KeeperFirstWithGuidanceLargeTextAndReducedEffects()
        {
            yield return Tap("Settings");
            foreach (var choice in new[] { "150%", "Large", "Reduced", "Done" }) yield return Tap(choice);
            yield return Tap("Explore");
            yield return Visit("RiverKeeper", "Talk");
            CheckLabels();
            yield return Tap("Answer");
            CheckLabels();
            yield return Tap("Back");
            CheckLabels();
            Assert.That(GameObject.Find("Goal").GetComponentInChildren<Text>().text, Is.EqualTo("Find the planks by the ferns."));
            yield return Visit("Work board", "Look");
            yield return Tap("Back");
            yield return Visit("Covered planks", "Uncover");
            CheckLabels();
            yield return Tap("Back");
            yield return Visit("Work board", "Plan");
            foreach (var inset in new[] { 0f, 0.09f })
            {
                var area = GameObject.Find("Safe area").GetComponent<RectTransform>();
                area.anchorMin = new Vector2(inset, 0);
                area.anchorMax = new Vector2(1 - inset / 2, 1);
                yield return null;
                CheckLabels();
            }
            yield return Tap("Plan 2");
            CheckLabels();
            Assert.That(Planks("Bundles"), Is.EqualTo(12));
            yield return Tap("Answer 3");
            yield return Tap("Check");
            Assert.That(Words("Cue"), Is.EqualTo("Point to each plank as you count."));
            CheckLabels();
            yield return Tap("Hint");
            Assert.That(Words("Cue"), Is.EqualTo("This bundle has four planks."));
            yield return Tap("Hint");
            Assert.That(Words("Cue"), Does.StartWith("4 + 4 + 4 = ?"));
            yield return Tap("Pause");
            Assert.That(GameObject.Find("Plan board"), Is.Null);
            CheckLabels();
            yield return Tap("Resume");
            yield return Tap("Show me");
            Assert.That(Words("Question"), Is.EqualTo("4 + 4 + 4 = 12"));
            CheckLabels();
            yield return Tap("Build");
            Assert.That(Deck(), Is.EqualTo(12));
            Assert.That(Object.FindAnyObjectByType<BridgeDeck>().Settled, "Reduced effects shows the finished deck");
            Assert.That(Part("Bridge patch").gameObject.activeSelf, "Guided work earns the same patch");
            CheckLabels();
            yield return Tap("Back");
            yield return Cross();
        }

        [UnityTest]
        public IEnumerator RelaunchKeepsTheExplorerSettingsPlaceAndUnfinishedPlan()
        {
            foreach (var choice in new[] { "Tone 5", "Style Curls", "Hair Honey", "Outfit Berry" }) yield return Tap(choice);
            yield return Tap("Settings");
            foreach (var choice in new[] { "125%", "Walking tab", "Fast", "Done" }) yield return Tap(choice);
            yield return Tap("Explore");
            yield return Accept();
            yield return Tap("Plan 1");
            yield return Tap("Answer 1");

            yield return Launch();
            Assert.That(GameObject.Find("Style Curls").GetComponent<Outline>().enabled);
            Assert.That(Part("Jacket").sharedMaterial.name, Is.EqualTo("Coat Berry"));
            Assert.That(Part("Curls").sharedMaterial.name, Is.EqualTo("Hair Honey"));
            Assert.That(Part("Skin").sharedMaterial.name, Is.EqualTo("Skin 5"));
            Assert.That(walk.GetComponent<ForestSettings>().Sensitivity, Is.EqualTo(1.4f));
            yield return Tap("Explore");
            Assert.That(Words("Observation"), Is.EqualTo("Your bridge plan is waiting."));
            CheckLabels();
            Assert.That(Vector3.Distance(player.position, GameObject.Find("Work board").transform.position), Is.LessThan(2.5f));
            yield return Tap("Back");
            Assert.That(GameObject.Find("Stick"), Is.Not.Null);
            yield return Visit("Work board", "Continue");
            Assert.That(GameObject.Find("Answer 1").GetComponent<Outline>().enabled);

            yield return Launch();
            yield return Tap("Explore");
            yield return Tap("Answer");
            Assert.That(GameObject.Find("Answer 1").GetComponent<Outline>().enabled);
            yield return Tap("Check");
            Assert.That(Words("Cue"), Is.EqualTo("Point to each plank as you count."));
        }

        [UnityTest]
        public IEnumerator AFailedSaveIsVisibleAndNeverGrantsProgress()
        {
            yield return Tap("Explore");
            yield return Accept();
            yield return Tap("Plan 1");
            yield return Tap("Show me");
            var kept = folder + "-kept";
            Directory.Move(folder, kept);
            File.WriteAllText(folder, "");

            yield return Tap("Build");
            Assert.That(Words("Observation"), Is.EqualTo("We couldn't save yet."));
            Assert.That(Deck(), Is.Zero);
            Assert.That(Part("Bridge patch").gameObject.activeSelf, Is.False);
            yield return Tap("Answer");
            Assert.That(Words("Observation"), Is.EqualTo("We couldn't save yet."), "Still blocked");
            yield return Tap("Back");
            Assert.That(GameObject.Find("Stick"), Is.Not.Null, "Exploring stays open");
            Assert.That(GameObject.Find("Save again"), Is.Not.Null);
            CheckLabels();

            File.Delete(folder);
            Directory.Move(kept, folder);
            yield return Tap("Save again");
            Assert.That(Deck(), Is.EqualTo(6));
            Assert.That(Part("Bridge patch").gameObject.activeSelf);
            yield return Tap("Back");
            Assert.That(GameObject.Find("Save again"), Is.Null);
            yield return Launch();
            Assert.That(Deck(), Is.EqualTo(6));
        }

        [UnityTest]
        public IEnumerator ADoubleTapNeverActsOnWhatAppearsNext()
        {
            yield return Tap("Explore");
            StandAt(GameObject.Find("RiverKeeper").transform.position - Vector3.forward * 1.8f);
            yield return null;
            yield return DoubleTap(Center("Interact"));
            Assert.That(Saved().Bridge.Accepted, Is.False, "Talking is not agreeing to help");
            Assert.That(GameObject.Find("Discovery"), Is.Not.Null, "The keeper's question stays open");
            yield return Tap("Back");
            yield return Accept();

            // The smaller plan covers the place where Hint and Show me appear.
            var card = GameObject.Find("Plan 1").transform.parent;
            foreach (var x in new[] { -478f, -292f, -96f })
            {
                yield return new WaitUntil(() => !GameObject.Find("Plan 1").GetComponent<TrailButton>().Resting);
                yield return DoubleTap(RectTransformUtility.WorldToScreenPoint(null, card.TransformPoint(new Vector3(x, -238))));
                var plan = Saved().Bridge.Activity.Value;
                Assert.That(plan.PlanId, Is.EqualTo("two-bundles"));
                Assert.That(plan.Outcome, Is.EqualTo(Outcome.Pending));
                Assert.That(plan.HintStep, Is.Zero);
                Assert.That(plan.Selection, Is.Null);
                yield return Tap("Change plan");
            }

            // Reopening the board with a waiting answer must not check it.
            yield return Tap("Plan 1");
            yield return Tap("Answer 3");
            var check = Center("Check");
            yield return Launch();
            yield return Tap("Explore");
            yield return Tap("Answer");
            yield return TapAt(check);
            Assert.That(Saved().Bridge.Activity.Value.Submissions, Is.Zero);
            yield return Tap("Check");
            Assert.That(Saved().Bridge.Activity.Value.Submissions, Is.EqualTo(1), "A calm tap still works");
        }

        [UnityTest]
        public IEnumerator LeavingTheAppSavesAWaitingHint()
        {
            yield return Tap("Explore");
            yield return Accept();
            yield return Tap("Plan 1");
            var block = BlockWrites();
            yield return Tap("Hint");
            Assert.That(Words("Observation"), Is.EqualTo("We couldn't save yet."));
            yield return Tap("Back");
            Directory.Delete(block);
            walk.SendMessage("OnApplicationPause", true);
            yield return null;
            Assert.That(Saved().Bridge.Activity.Value.HintStep, Is.EqualTo(1));
            yield return Tap("Resume");
            Assert.That(GameObject.Find("Save again"), Is.Null);
            Assert.That(GameObject.Find("Plan board"), Is.Null, "The child had chosen to explore");
            yield return Visit("Work board", "Continue");
            Assert.That(Words("Cue"), Is.EqualTo("This bundle has three planks."));
            Assert.That(Saved().Bridge.Activity.Value.HintStep, Is.EqualTo(1), "Counted once");
        }

        [UnityTest]
        public IEnumerator LeavingTheAppSavesAWaitingBridgeAndShowsItOnReturn()
        {
            yield return Tap("Explore");
            yield return Accept();
            yield return Tap("Plan 1");
            yield return Tap("Show me");
            var block = BlockWrites();
            yield return Tap("Build");
            walk.SendMessage("OnApplicationPause", true);
            yield return null;
            Assert.That(Saved().Bridge.Completed, Is.False, "Still blocked");
            Directory.Delete(block);
            walk.SendMessage("OnApplicationPause", true);
            yield return null;
            Assert.That(Saved().Bridge.OwnedRewardId, Is.EqualTo("patch.bridge"));
            yield return Tap("Resume");
            Assert.That(Words("Observation"), Does.StartWith("We can cross again!"));
            Assert.That(Deck(), Is.EqualTo(6));
            Assert.That(Part("Bridge patch").gameObject.activeSelf);
            yield return Tap("Back");
            yield return Launch();
            Assert.That(Deck(), Is.EqualTo(6));
        }

        [UnityTest]
        public IEnumerator AMissingPlanLeavesTheForestOpenAndTheSaveAlone([Values(null, "not a plan", "newer")] string text)
        {
            if (text == "newer")
                text = File.ReadAllText(Path.Combine(Application.dataPath, "Zuppi", "Content", "equal-groups.json"))
                    .Replace("\"revision\": 1", "\"revision\": 2");
            yield return Tap("Explore");
            yield return Accept();
            yield return Tap("Plan 1");
            yield return Tap("Answer 1");
            var files = Directory.GetFiles(folder, "*.json").ToDictionary(file => file, File.ReadAllText);

            void Lose(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode) =>
                typeof(BridgeStory).GetField("content", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                    .SetValue(Object.FindAnyObjectByType<BridgeStory>(), text == null ? null : new TextAsset(text));
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += Lose;
            LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("^The bridge plan could not be read"));
            yield return Launch();
            UnityEngine.SceneManagement.SceneManager.sceneLoaded -= Lose;
            yield return Tap("Explore");
            yield return Visit("Work board", "Look");
            Assert.That(Words("Observation"), Is.EqualTo("The plan isn't ready yet."));
            CheckLabels();
            yield return Tap("Answer");
            Assert.That(Words("Observation"), Is.EqualTo("The plan isn't ready yet."), "Try again");
            yield return Tap("Back");
            Assert.That(GameObject.Find("Stick"), Is.Not.Null);
            foreach (var file in files) Assert.That(File.ReadAllText(file.Key), Is.EqualTo(file.Value));

            yield return Launch();
            yield return Tap("Explore");
            yield return Tap("Answer");
            Assert.That(GameObject.Find("Answer 1").GetComponent<Outline>().enabled, "The plan and answer are still there");
        }

        [UnityTest]
        public IEnumerator ResumingDoesNotReopenABoardTheChildLeft()
        {
            yield return Tap("Explore");
            yield return Accept();
            yield return Tap("Plan 1");
            var block = BlockWrites();
            yield return Tap("Hint");
            yield return Tap("Back");
            yield return Visit("RiverKeeper", "Talk");
            Assert.That(Words("Observation"), Is.EqualTo("We couldn't save yet."));
            Directory.Delete(block);
            walk.SendMessage("OnApplicationPause", true);
            yield return null;
            yield return Tap("Resume");
            Assert.That(GameObject.Find("Discovery"), Is.Null);
            Assert.That(GameObject.Find("Plan board"), Is.Null);
            Assert.That(GameObject.Find("Stick"), Is.Not.Null);
            Assert.That(Saved().Bridge.Activity.Value.HintStep, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator ADoubleTapOnRetryDoesNotPressTheBoardBehindIt()
        {
            yield return Tap("Explore");
            yield return Accept();
            yield return Tap("Plan 1");
            yield return Tap("Answer 1");
            var check = Center("Check");
            var block = BlockWrites();
            yield return Tap("Answer 3");
            Directory.Delete(block);
            yield return Tap("Answer");
            yield return TapAt(check);
            Assert.That(Saved().Bridge.Activity.Value.Selection, Is.Not.Null);
            Assert.That(Saved().Bridge.Activity.Value.Submissions, Is.Zero);
        }

        [UnityTest]
        public IEnumerator AnAdventureThatComesBackCanBeOpenedAgain()
        {
            yield return Tap("Explore");
            yield return Accept();
            yield return Tap("Plan 1");
            var away = folder + "-away";
            Directory.Move(folder, away);
            yield return Launch();
            Assert.That(Words("Explore"), Is.EqualTo("Explore"), "Storage that is not ready looks like a first launch");
            Directory.Move(away, folder);
            yield return Tap("Explore");
            yield return Tap("Save again");
            yield return null;
            Find();
            Assert.That(Words("Explore"), Is.EqualTo("Continue"));
            yield return Tap("Explore");
            Assert.That(Words("Observation"), Is.EqualTo("Your bridge plan is waiting."));
        }

        [UnityTest]
        public IEnumerator NewAdventureOpensAnAdventureThatCameBack()
        {
            yield return Tap("Explore");
            yield return Accept();
            yield return Tap("Plan 1");
            var away = folder + "-away";
            Directory.Move(folder, away);
            yield return Launch();
            yield return Tap("Explore");
            Directory.Delete(folder, true);
            Directory.Move(away, folder);
            yield return Tap("Pause");
            yield return Tap("New adventure");
            yield return Tap("Start new");
            yield return null;
            Find();
            Assert.That(Words("Explore"), Is.EqualTo("Continue"));
            Assert.That(Saved().Bridge.Activity.Value.PlanId, Is.EqualTo("two-bundles"), "Not replaced");
        }

        IEnumerator DoubleTap(Vector2 position)
        {
            yield return TapAt(position);
            yield return TapAt(position);
        }

        [UnityTest]
        public IEnumerator AnUnreadableSaveIsKeptAndExplained()
        {
            Directory.CreateDirectory(folder);
            var file = Path.Combine(folder, "zuppi-save-a.json");
            File.WriteAllText(file, "{\"schemaVersion\": 99}");
            yield return Launch();
            Assert.That(GameObject.Find("Explore"), Is.Null);
            Assert.That(Words("Observation"), Does.StartWith("We can't open your adventure yet."));
            CheckLabels();
            yield return Tap("Answer");
            yield return null;
            Assert.That(Words("Observation"), Does.StartWith("We can't open your adventure yet."));
            Assert.That(File.ReadAllText(file), Does.Contain("99"));
            File.Delete(file);
            yield return Tap("Answer");
            yield return null;
            Assert.That(GameObject.Find("Explore"), Is.Not.Null);
        }

        [UnityTest]
        public IEnumerator ANewAdventureAsksFirstAndKeepsSettings()
        {
            Assert.That(NewAdventure().gameObject.activeSelf, Is.False, "Nothing to replace yet");
            yield return Tap("Outfit Berry");
            yield return Tap("Settings");
            foreach (var choice in new[] { "150%", "Large", "Reduced", "Done" }) yield return Tap(choice);
            yield return Tap("Explore");
            yield return Accept();
            yield return Tap("Plan 1");
            yield return Tap("Show me");
            yield return Tap("Build");

            // The question covers the reward message without closing it.
            yield return Tap("Pause");
            foreach (var inset in new[] { 0f, 0.12f })
            {
                Inset(inset);
                yield return null;
                CheckLabels();
            }
            var twice = Center("New adventure");
            yield return Tap("New adventure");
            Assert.That(GameObject.Find("Resume"), Is.Null);
            Assert.That(Words("Observation"), Is.EqualTo("This adventure will be gone. Start a new one?"));
            CheckLabels();
            Inset(0);
            yield return null;
            CheckLabels();
            var danger = GameObject.Find("Start new").GetComponent<RectTransform>();
            Assert.That(RectTransformUtility.RectangleContainsScreenPoint(danger, twice), Is.False, "A double tap is not an answer");
            yield return Tap("Keep mine");
            Assert.That(walk.Paused);
            yield return Tap("New adventure");
            keyboard = InputSystem.AddDevice<Keyboard>();
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Escape));
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
            Assert.That(GameObject.Find("Start new"), Is.Null, "Escape keeps the adventure");
            yield return Tap("New adventure");
            walk.SendMessage("OnApplicationPause", true);
            walk.SendMessage("OnApplicationPause", false);
            yield return null;
            Assert.That(GameObject.Find("Start new"), Is.Null, "Leaving the app keeps the adventure");
            yield return Tap("Resume");
            Assert.That(Words("Observation"), Does.StartWith("We can cross again!"));
            yield return Tap("Back");
            Assert.That(Deck(), Is.EqualTo(6));

            yield return Tap("Pause");
            yield return Tap("New adventure");
            yield return Tap("Start new");
            yield return Reopen();
            CheckFresh();
            yield return Launch();
            CheckFresh();
            Assert.That(NewAdventure().gameObject.activeSelf, Is.False);

            // The whole mission is there again, with every line on the board.
            yield return Tap("Explore");
            Assert.That(Vector3.Distance(player.position, new Vector3(0, 0, -4)), Is.LessThan(0.5f));
            yield return Accept();
            yield return Tap("Plan 2");
            yield return Tap("Show me");
            yield return Tap("Build");
            Assert.That(Deck(), Is.EqualTo(12));
            Assert.That(Part("Bridge patch").gameObject.activeSelf);

            void CheckFresh()
            {
                Assert.That(Words("Explore"), Is.EqualTo("Explore"));
                Assert.That(Deck(), Is.Zero);
                Assert.That(Part("Bridge patch").gameObject.activeSelf, Is.False);
                Assert.That(GameObject.Find("PlankCover"), Is.Not.Null);
                Assert.That(Part("Jacket").sharedMaterial.name, Is.Not.EqualTo("Coat Berry"));
                Assert.That(walk.GetComponent<ForestSettings>().ReducedEffects, "Settings stay");
                Assert.That(Object.FindAnyObjectByType<BridgeStory>().Journal.Current.Preferences.TextSize, Is.EqualTo(2));
            }
        }

        [UnityTest]
        public IEnumerator AFailedNewAdventureKeepsTheOldOne()
        {
            yield return Tap("Explore");
            yield return Accept();
            yield return Tap("Plan 1");
            yield return Tap("Show me");
            yield return Tap("Build");
            yield return Tap("Back");
            var kept = folder + "-kept";
            Directory.Move(folder, kept);
            File.WriteAllText(folder, "");

            yield return Tap("Pause");
            yield return Tap("New adventure");
            yield return Tap("Start new");
            Assert.That(Words("Observation"), Is.EqualTo("We couldn't save yet. Your adventure is safe."));
            CheckLabels();
            Assert.That(Deck(), Is.EqualTo(6));
            yield return Tap("Keep mine");
            yield return Tap("Resume");
            Assert.That(GameObject.Find("Stick"), Is.Not.Null);
            Assert.That(GameObject.Find("Save again"), Is.Null, "Nothing of the child's is waiting to be saved");

            yield return Tap("Pause");
            yield return Tap("New adventure");
            yield return Tap("Start new");
            File.Delete(folder);
            Directory.Move(kept, folder);
            yield return Tap("Start new");
            yield return Reopen();
            Assert.That(Words("Explore"), Is.EqualTo("Explore"));
            Assert.That(Deck(), Is.Zero);
        }

        TrailButton NewAdventure() => walk.GetComponentsInChildren<TrailButton>(true).Single(button => button.name == "New adventure");

        static void Inset(float edge)
        {
            var area = GameObject.Find("Safe area").GetComponent<RectTransform>();
            area.anchorMin = new Vector2(edge / 3, edge);
            area.anchorMax = new Vector2(1 - edge, 1 - edge / 6);
        }

        // Wait for the game to open its own scene again.
        IEnumerator Reopen()
        {
            for (var i = 0; i < 30 && walk; i++) yield return null;
            Assert.That(!walk, "The forest did not reopen");
            yield return null;
            Find();
        }

        // Walk over the new deck, push against every side and come back.
        IEnumerator Cross()
        {
            var friend = Object.FindAnyObjectByType<TrailCompanion>().transform;
            if (pad == null || !pad.added) pad = InputSystem.AddDevice<Gamepad>();
            StandAt(new Vector3(0, 0, 11));
            yield return null;
            yield return WalkTo(new Vector2(0, 15));
            foreach (var side in new[] { Vector2.left, Vector2.right })
            {
                for (var i = 0; i < 25; i++) { Aim(side); yield return null; }
                Assert.That(Mathf.Abs(player.position.x), Is.LessThan(1.3f));
                Assert.That(player.position.y, Is.EqualTo(0).Within(0.06f));
            }
            yield return WalkTo(new Vector2(0, 15));
            yield return WalkTo(new Vector2(0, 20.5f));
            foreach (var side in new[] { new Vector2(1, -0.6f), Vector2.up, new Vector2(-1, 0.2f), new Vector2(-1, -1) })
                for (var i = 0; i < 40; i++)
                {
                    Aim(side);
                    yield return null;
                    Assert.That(player.position.y, Is.EqualTo(0).Within(0.06f), $"Left the ground at {player.position}");
                    Assert.That(player.position.z, Is.LessThan(39.4f));
                }
            Assert.That(Vector3.Distance(friend.position, player.position), Is.LessThan(2));
            yield return WalkTo(new Vector2(0, 20));
            yield return WalkTo(new Vector2(0, 11));
            Move(Vector2.zero);
            yield return null;
        }

        IEnumerator WalkTo(Vector2 target)
        {
            for (var i = 0; i < 200; i++)
            {
                var offset = target - new Vector2(player.position.x, player.position.z);
                if (offset.magnitude < 0.24f) yield break;
                Aim(offset);
                yield return null;
            }
            Assert.Fail($"Blocked on the way to {target} at {player.position}");
        }
    }
}
