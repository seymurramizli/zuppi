using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Zuppi.Rules.Learning;
using Zuppi.Saves;

namespace Zuppi.Exploration.Tests
{
    // Walks the recovery matrix in docs/MVP_BACKLOG.md. Opening the scene again reads only the files,
    // as a closed app does. Ending the real app still needs a phone.
    public class RecoveryMatrixTests : ForestPlay
    {
        public enum Away { InTheForest, InAnotherApp, AppClosed }
        public enum Cut { DraftHalfWritten, DraftReady, OldSlotGone, AfterTheSave }

        [UnityTest]
        public IEnumerator FoundPlanksStayFoundBeforeMeetingTheKeeper([Values] Away away)
        {
            yield return Tap("Explore");
            yield return Visit("Covered planks", "Uncover");
            yield return LeaveAndReturn(away);
            if (away != Away.AppClosed) yield return Tap("Back");

            Assert.That(GameObject.Find("PlankCover"), Is.Null);
            Assert.That(GameObject.Find("Goal"), Is.Null, "Nothing was accepted");
            yield return Visit("Work board", "Look");
            yield return Tap("Back");
            yield return Visit("RiverKeeper", "Talk");
            Assert.That(Words("Observation"), Is.EqualTo("The bridge needs new planks. Can you help?"));
            yield return Tap("Answer");
            yield return Tap("Back");
            Assert.That(Words("Goal"), Does.StartWith("Plan the bridge"), "No need to find the planks again");
            yield return Visit("Work board", "Plan");
        }

        [UnityTest]
        public IEnumerator AChosenAnswerWaitsWithoutBeingSubmitted([Values] Away away)
        {
            yield return OpenPlan();
            yield return Tap("Answer 1");
            yield return ReturnToTheSameBoard(away);
            Assert.That(Chosen(), Is.EqualTo(new[] { "Answer 1" }));
            Assert.That(Button("Check").interactable);
            Assert.That(Activity().Submissions, Is.Zero);
            yield return Tap("Answer 2");
            yield return Finish(Outcome.Independent);
        }

        [UnityTest]
        public IEnumerator AWrongAnswerAndHintAreCountedOnce([Values] Away away)
        {
            yield return OpenPlan();
            yield return Tap("Answer 3");
            yield return Tap("Check");
            yield return Tap("Hint");
            yield return ReturnToTheSameBoard(away);
            Assert.That(Words("Cue"), Is.EqualTo("This bundle has three planks."));
            Assert.That(Chosen(), Is.Empty);
            Assert.That(Button("Check").interactable, Is.False);
            Assert.That(Activity().Submissions, Is.EqualTo(1));
            Assert.That(Activity().SingleGroupErrors, Is.EqualTo(1));
            Assert.That(Activity().HintStep, Is.EqualTo(1));
            yield return Tap("Answer 2");
            yield return Finish(Outcome.Hinted);
            Assert.That(Activity().Submissions, Is.EqualTo(2));
        }

        [UnityTest]
        public IEnumerator AShownExampleIsReadyToBuildWithoutAnotherQuestion([Values] Away away)
        {
            yield return OpenPlan();
            yield return Tap("Show me");
            yield return ReturnToTheSameBoard(away, "Build");
            Assert.That(Words("Question"), Is.EqualTo("3 + 3 = 6"));
            Assert.That(GameObject.Find("Answer 1"), Is.Null);
            Assert.That(GameObject.Find("Check"), Is.Null);
            yield return Finish(Outcome.Guided);
            Assert.That(Activity().Submissions, Is.Zero);
        }

        // Each case leaves the files as they are when the app ends at that moment of saving the bridge.
        [UnityTest]
        public IEnumerator ABuildCutOffIsEitherReadyAgainOrComplete([Values] Cut cut)
        {
            yield return OpenPlan();
            yield return Tap("Show me");
            var before = Files();
            yield return Tap("Build");
            Assert.That(Object.FindAnyObjectByType<BridgeDeck>().Settled, Is.False, "The planks are still falling");
            var after = Files();
            var written = after.Single(file => !before.TryGetValue(file.Key, out var old) || !old.SequenceEqual(file.Value));

            if (cut != Cut.AfterTheSave)
            {
                foreach (var file in before) File.WriteAllBytes(file.Key, file.Value);
                var draft = cut == Cut.DraftHalfWritten ? written.Value.Take(written.Value.Length / 2).ToArray() : written.Value;
                File.WriteAllBytes(Path.Combine(folder, "zuppi-save.tmp"), draft);
                if (cut == Cut.OldSlotGone) File.Delete(written.Key);
            }

            yield return Launch();
            Assert.That(GameObject.Find("Discovery"), Is.Null, "Nothing was lost, so there is nothing to explain");
            if (cut != Cut.AfterTheSave)
            {
                CheckUnbuilt();
                yield return Tap("Explore");
                yield return Tap("Answer");
                yield return Tap("Build");
                yield return Launch();
            }
            CheckBuilt(Outcome.Guided);
            Assert.That(Object.FindAnyObjectByType<BridgeDeck>().Settled);
            yield return Tap("Explore");
            Assert.That(GameObject.Find("Discovery"), Is.Null);
            yield return Visit("Work board", "Look");
            Assert.That(GameObject.Find("Build"), Is.Null, "The bridge cannot be built twice");
        }

        [UnityTest]
        public IEnumerator ADamagedLatestSaveGoesBackOneStepAndSaysSo()
        {
            yield return OpenPlan();
            yield return Tap("Show me");
            yield return Tap("Build");
            var newest = Newest();
            File.WriteAllBytes(newest, File.ReadAllBytes(newest).Take(40).ToArray());

            yield return Launch();
            Assert.That(Words("Observation"), Is.EqualTo("We went back to your last safe spot."));
            CheckLabels();
            CheckUnbuilt();
            yield return Tap("Back");
            yield return Tap("Explore");
            yield return Tap("Answer");
            yield return Finish(Outcome.Guided);
            yield return Launch();
            Assert.That(GameObject.Find("Discovery"), Is.Null, "Said once");
            CheckBuilt(Outcome.Guided);
        }

        [UnityTest]
        public IEnumerator FilesNobodyCanReadAreKept([Values("damaged", "newer")] string kind)
        {
            yield return OpenPlan();
            yield return Tap("Show me");
            yield return Tap("Build");
            if (kind == "damaged")
                foreach (var file in Files()) File.WriteAllBytes(file.Key, file.Value.Take(40).ToArray());
            else
                File.WriteAllText(Newest(), File.ReadAllText(Newest()).Replace("\"schemaVersion\": 2", "\"schemaVersion\": 3"));
            var kept = Files();

            yield return Launch();
            for (var i = 0; i < 2; i++)
            {
                Assert.That(Words("Observation"), Does.StartWith("We can't open your adventure yet."));
                CheckUnbuilt();
                walk.SendMessage("OnApplicationPause", true);
                yield return null;
                Assert.That(Words("Observation"), Does.StartWith("We can't open your adventure yet."), "Leaving keeps the message");
                yield return Tap("Answer");
                yield return null;
                Find();
            }
            Assert.That(Files(), Is.EqualTo(kept));
        }

        IEnumerator OpenPlan()
        {
            yield return Tap("Explore");
            yield return Accept();
            yield return Tap("Plan 1");
        }

        // Leaves an open board or message, and comes back to the forest or, after another app, to the same screen.
        IEnumerator LeaveAndReturn(Away away)
        {
            switch (away)
            {
                case Away.InAnotherApp:
                    walk.SendMessage("OnApplicationPause", true);
                    walk.SendMessage("OnApplicationPause", false);
                    yield return null;
                    Assert.That(walk.Paused, "The child chooses when to go on");
                    yield return Tap("Resume");
                    break;
                case Away.AppClosed:
                    yield return Launch();
                    yield return Tap("Explore");
                    break;
            }
        }

        IEnumerator ReturnToTheSameBoard(Away away, string verb = "Continue")
        {
            var before = Saved().Bridge;
            if (away == Away.InTheForest)
            {
                yield return Tap("Leave");
                Assert.That(GameObject.Find("Stick"), Is.Not.Null);
                yield return Visit("Work board", verb);
            }
            else yield return LeaveAndReturn(away);
            if (away == Away.AppClosed) yield return Tap("Answer");
            Assert.That(GameObject.Find("Plan board"), Is.Not.Null);
            Assert.That(Planks("Bundles"), Is.EqualTo(6));
            Assert.That(Saved().Bridge, Is.EqualTo(before));
            CheckUnbuilt();
        }

        IEnumerator Finish(Outcome outcome)
        {
            if (GameObject.Find("Check")) yield return Tap("Check");
            yield return Tap("Build");
            CheckBuilt(outcome);
        }

        void CheckBuilt(Outcome outcome)
        {
            var bridge = Saved().Bridge;
            Assert.That(bridge.Completed);
            Assert.That(bridge.OwnedRewardId, Is.EqualTo("patch.bridge"));
            Assert.That(bridge.Activity.Value.Outcome, Is.EqualTo(outcome));
            Assert.That(Deck(), Is.EqualTo(6));
            Assert.That(Part("Bridge patch").gameObject.activeSelf);
        }

        void CheckUnbuilt()
        {
            Assert.That(Deck(), Is.Zero);
            Assert.That(Part("Bridge patch").gameObject.activeSelf, Is.False);
        }

        EqualGroupsRecord Activity() => Saved().Bridge.Activity.Value;

        static string[] Chosen() => new[] { "Answer 1", "Answer 2", "Answer 3" }
            .Where(name => GameObject.Find(name).GetComponent<Outline>().enabled).ToArray();

        Dictionary<string, byte[]> Files() =>
            Directory.GetFiles(folder, "*.json").ToDictionary(file => file, File.ReadAllBytes);

        string Newest() => Files().Keys.OrderBy(file => SnapshotCodec.Read(File.ReadAllBytes(file)).Generation).Last();
    }
}
