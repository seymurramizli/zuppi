using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Zuppi.Rules;

namespace Zuppi.Exploration.Tests
{
    // The voice explains each button once, for a child who cannot read its label.
    public class BoardPromptTests : ForestPlay
    {
        internal static readonly string[] Prompts = { "tap-number", "tap-hint", "tap-show-me", "tap-check", "tap-build" };
        static readonly string[] Lines =
        {
            "choose-plan", "count", "other-bundles", "same-number", "one-bundle-three-bundles", "add-three-bundles", "answer-three-bundles"
        };

        // Silent and longer than any test, so each test decides when a line ends.
        static void Record(Scene scene, LoadSceneMode mode) =>
            SetLines(Lines.Concat(Prompts).Select(name => AudioClip.Create(name, 1323000, 1, 44100, false)).ToArray());

        [SetUp]
        public void UseSilentLines() => SceneManager.sceneLoaded += Record;

        [TearDown]
        public void ForgetSilentLines() => SceneManager.sceneLoaded -= Record;

        static string Saying() => Source("Voice").isPlaying ? Source("Voice").clip.name : null;

        // Ends the line being spoken and waits for the breath before the next.
        static IEnumerator End()
        {
            Source("Voice").Stop();
            for (var i = 0; i < 20; i++) yield return null;
        }

        static string[] Rings() => GameObject.Find("Plan board").GetComponentsInChildren<Image>()
            .Where(image => image.name.EndsWith(" ring")).Select(image => image.name.Replace(" ring", "")).OrderBy(name => name).ToArray();

        static void Explains(string line, string words, params string[] buttons)
        {
            Assert.That(Saying(), Is.EqualTo(line));
            Assert.That(Rings(), Is.EqualTo(buttons));
            Assert.That(Words("Cue"), Is.EqualTo(words));
            Assert.That(GameObject.Find("Cue light"), Is.Not.Null);
            CheckLabels();
        }

        static void Quiet(string cue)
        {
            Assert.That(Saying(), Is.Null);
            Assert.That(Rings(), Is.Empty);
            Assert.That(Words("Cue"), Is.EqualTo(cue));
        }

        [UnityTest]
        public IEnumerator EachButtonIsExplainedOnceWhenItIsNeeded([Values(false, true)] bool large)
        {
            yield return OpenPlan(NewPlan());
            if (large)
            {
                yield return Tap("Pause");
                yield return Tap("Settings");
                foreach (var choice in new[] { "150%", "Large", "Done", "Resume" }) yield return Tap(choice);
            }
            yield return End();
            Assert.That(Saying(), Is.Null, "Choosing a plan needs no explanation");
            yield return Tap("Plan 2");
            Assert.That(Saying(), Is.EqualTo("count"));
            Assert.That(Rings(), Is.Empty, "The question comes first");
            yield return End();
            Explains("tap-number", "Tap a number.", "Answer 1", "Answer 2", "Answer 3");
            yield return End();
            Explains("tap-hint", "For a clue, tap Hint.", "Hint");
            yield return End();
            Explains("tap-show-me", "To see the answer, tap Show me.", "Show me");
            yield return End();
            Quiet("Count all the planks.");

            yield return Tap("Answer 1");
            yield return null;
            Explains("tap-check", "Tap Check to see if you're right.", "Check");
            yield return End();
            yield return Tap("Answer 2");
            yield return End();
            Quiet("Count all the planks.");

            yield return Tap("Listen");
            Assert.That(Saying(), Is.EqualTo("count"));
            yield return End();
            Explains("tap-check", "Tap Check to see if you're right.", "Check");
            Assert.That(Saved().Bridge.Activity.Value.HintStep, Is.Zero, "Explaining a button is not a hint");

            yield return Tap("Show me");
            Assert.That(Saying(), Is.EqualTo("answer-three-bundles"), "The answer is not covered");
            Assert.That(Words("Cue"), Is.EqualTo("Four and four and four make twelve."));
            yield return End();
            Explains("tap-build", "Tap Build to fix the bridge.", "Build");
            yield return Tap("Leave");
            yield return End();
            Assert.That(Saying(), Is.Null, "Leaving forgets what was waiting");
        }

        [UnityTest]
        public IEnumerator AChildWhoIsAlreadyBusyIsNotInterrupted()
        {
            yield return OpenPlan(NewPlan());
            yield return Tap("Plan 2");
            yield return Tap("Answer 2");
            Assert.That(Saying(), Is.EqualTo("count"), "The question is not cut off");
            yield return End();
            Explains("tap-check", "Tap Check to see if you're right.", "Check");
            yield return Tap("Check");
            Assert.That(Saying(), Is.EqualTo("other-bundles"));
            yield return End();
            Explains("tap-hint", "For a clue, tap Hint.", "Hint");
            yield return Tap("Hint");
            Assert.That(Saying(), Is.EqualTo("one-bundle-three-bundles"));
            yield return End();
            Quiet("This bundle has four planks.");
        }

        [UnityTest]
        public IEnumerator PauseHoldsAPromptAndReturningDoesNotRepeatIt()
        {
            yield return OpenPlan(NewPlan().ChoosePlan("three-bundles"));
            yield return End();
            Assert.That(Saying(), Is.EqualTo("tap-number"));
            yield return Tap("Pause");
            for (var i = 0; i < 40; i++) yield return null;
            Assert.That(Saying(), Is.Null);
            Assert.That(Object.FindAnyObjectByType<BoardVoice>().Speaking, Is.False, "Music comes back while prompts wait");
            yield return Tap("Resume");
            Explains("tap-number", "Tap a number.", "Answer 1", "Answer 2", "Answer 3");
            Assert.That(Object.FindAnyObjectByType<BoardVoice>().Speaking, Is.True);
            yield return Tap("Leave");
            yield return Visit("Work board", "Continue");
            Assert.That(Saying(), Is.EqualTo("count"));
            yield return End();
            Assert.That(Saying(), Is.EqualTo("tap-hint"), "Goes on with the buttons not explained yet");
        }

        [UnityTest]
        public IEnumerator PromptsFollowReadAloudAndSubtitles()
        {
            yield return OpenPlan(NewPlan().ChoosePlan("three-bundles"), readAloud: false);
            yield return End();
            Quiet("Count all the planks.");
            yield return Tap("Answer 1");
            yield return End();
            Quiet("Count all the planks.");
            yield return Tap("Pause");
            yield return Tap("Settings");
            yield return Tap("Words tab");
            yield return Tap("Subtitles off");
            yield return Tap("Done");
            yield return Tap("Resume");
            yield return Tap("Listen");
            yield return End();
            Assert.That(Saying(), Is.EqualTo("tap-check"), "Listen always explains");
            Assert.That(Rings(), Is.EqualTo(new[] { "Check" }), "The ring is a picture, not a subtitle");
            Assert.That(Words("Cue"), Is.EqualTo("Count all the planks."));
        }
    }
}
