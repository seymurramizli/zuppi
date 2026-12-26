using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Zuppi.Rules;
using Zuppi.Rules.Learning;
using Zuppi.Saves;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace Zuppi.Exploration.Tests
{
    public class ForestSoundTests : ForestPlay
    {
        static AudioSource Source(string name) =>
            GameObject.Find("Forest Walk").transform.Find("Sounds/" + name).GetComponent<AudioSource>();

        // Replaces the recordings, whichever ones the project has.
        static void SetLines(params AudioClip[] clips) =>
            typeof(BoardVoice).GetField("lines", BindingFlags.NonPublic | BindingFlags.Instance)
                .SetValue(Object.FindAnyObjectByType<BoardVoice>(), clips);

        // Drag along the slider in several moves, as a finger does.
        IEnumerator Slide(string level, float from, float to)
        {
            screen ??= InputSystem.AddDevice<Touchscreen>();
            var bar = (RectTransform)GameObject.Find(level).transform;
            Vector2 At(float share) => RectTransformUtility.WorldToScreenPoint(null,
                bar.TransformPoint(new Vector2(Mathf.Lerp(bar.rect.xMin + 36, bar.rect.xMax - 36, share), 0)));
            Touch(4, TouchPhase.Began, At(from));
            yield return null;
            for (var i = 1; i <= 5; i++)
            {
                Touch(4, TouchPhase.Moved, At(Mathf.Lerp(from, to, i / 5f)));
                yield return null;
            }
            Touch(4, TouchPhase.Ended, At(to));
            yield return null;
            yield return null;
        }

        [UnityTest]
        public IEnumerator TheRiverEasesInFollowsTheChildAndRestsOnPause()
        {
            var river = Source("River");
            Assert.That(river.volume, Is.LessThan(0.05f), "Starts from near silence");
            for (var i = 0; i < 60; i++) yield return null;
            var settled = river.volume;
            Assert.That(settled, Is.GreaterThan(0.1f));
            yield return Tap("Explore");
            var far = Vector3.Distance(camera.transform.position, river.transform.position);
            StandAt(new Vector3(0, 0, 11));
            yield return null;
            yield return null;
            Assert.That(Vector3.Distance(camera.transform.position, river.transform.position), Is.LessThan(far / 2));

            yield return Tap("Pause");
            Assert.That(river.isPlaying, Is.False);
            yield return Tap("Settings");
            Assert.That(river.isPlaying, "Settings lets the child hear the level");
            yield return Tap("Done");
            Assert.That(river.isPlaying, Is.False);
            yield return Tap("Resume");
            Assert.That(river.isPlaying);
            Assert.That(river.volume, Is.LessThan(settled / 2), "Returns gently");
            walk.SendMessage("OnApplicationPause", true);
            yield return null;
            Assert.That(river.isPlaying, Is.False);
        }

        [UnityTest]
        public IEnumerator FootstepsFollowTheFeetAndStopWithThem()
        {
            yield return Tap("Explore");
            pad = InputSystem.AddDevice<Gamepad>();
            var walker = player.GetComponent<TrailWalker>();
            var heard = new List<float>();
            walker.Stepped += heard.Add;
            for (var i = 0; i < 30; i++) yield return null;
            Assert.That(heard, Is.Empty, "Standing still is quiet");

            Aim(Vector2.up);
            for (var i = 0; i < 60; i++) yield return null;
            // A running cycle lasts 0.38 seconds and lands both feet.
            Assert.That(heard.Count, Is.InRange(7, 12));
            Assert.That(heard[heard.Count - 1], Is.GreaterThan(0.9f));
            Move(Vector2.zero);
            for (var i = 0; i < 15; i++) yield return null;
            var total = heard.Count;
            for (var i = 0; i < 30; i++) yield return null;
            Assert.That(heard.Count, Is.EqualTo(total));
        }

        [UnityTest]
        public IEnumerator TheSoundLevelIsHeardAtOnceKeptAndCanBeOff()
        {
            for (var i = 0; i < 60; i++) yield return null;
            var river = Source("River");
            var usual = river.volume;
            yield return Tap("Settings");
            foreach (var choice in new[] { "150%", "Large", "Sound tab" }) yield return Tap(choice);
            CheckLabels();
            Assert.That(Words("Credits"), Does.Contain("National Park Service"));
            var slider = GameObject.Find("Sounds level").GetComponent<Slider>();
            Assert.That(slider.value, Is.EqualTo(7));
            yield return Slide("Sounds level", 0.7f, 1);
            Assert.That(slider.value, Is.EqualTo(10));
            Assert.That(river.volume, Is.GreaterThan(usual));
            CheckLabels();
            yield return Slide("Sounds level", 1, 0);
            Assert.That(slider.value, Is.Zero);
            Assert.That(GameObject.Find("Sounds number").GetComponent<Text>().text, Is.EqualTo("Off"));
            Assert.That(river.isPlaying, Is.False);
            yield return Tap("Done");

            yield return Launch();
            for (var i = 0; i < 10; i++) yield return null;
            foreach (var name in new[] { "Air", "River", "Bird", "Steps", "Wood" }) Assert.That(Source(name).isPlaying, Is.False, name);
            yield return Tap("Settings");
            yield return Tap("Sound tab");
            Assert.That(GameObject.Find("Sounds level").GetComponent<Slider>().value, Is.Zero);
            // Suspending the app also keeps a level that was just chosen.
            yield return Slide("Sounds level", 0, 0.4f);
            Assert.That(Source("River").isPlaying);
            walk.SendMessage("OnApplicationPause", true);
            yield return Launch();
            yield return Tap("Settings");
            Assert.That(GameObject.Find("Sounds level"), Is.Null, "Settings opens on the first page");
            yield return Tap("Sound tab");
            Assert.That(GameObject.Find("Sounds level").GetComponent<Slider>().value, Is.EqualTo(4));
            Assert.That(GameObject.Find("Music level").GetComponent<Slider>().value, Is.EqualTo(6), "Each level is separate");
            yield return Tap("Display tab");
            Assert.That(GameObject.Find("Effects"), Is.Not.Null);
            Assert.That(GameObject.Find("Credits"), Is.Null, "Credits stay on the Sound page");
        }

        [UnityTest]
        public IEnumerator EveryPlankKnocksOnceOnlyWhileTheBridgeIsBuilt([Values("two-bundles", "three-bundles")] string plan)
        {
            // Start from a saved plan that is ready to build.
            var definition = EqualGroupsDefinition.Parse(File.ReadAllText(
                Path.Combine(Application.dataPath, "Zuppi", "Content", "equal-groups.json")));
            var store = new SaveStore(folder, _ => true);
            store.Load(out var save);
            save.Bridge = new BridgeSession().Uncover().Talk().Accept().OpenBoard(definition).ChoosePlan(plan).ShowMe().Record;
            Assert.That(store.Save(save));
            yield return Launch();
            yield return Tap("Explore");
            yield return Tap("Answer");
            var landed = new List<int>();
            Object.FindAnyObjectByType<BridgeDeck>().Landed += landed.Add;
            yield return Tap("Build");
            for (var i = 0; i < 120; i++) yield return null;
            var count = plan == "two-bundles" ? 6 : 12;
            Assert.That(landed.Count, Is.EqualTo(count));
            Assert.That(landed, Is.Ordered.And.Unique);

            yield return Launch();
            landed.Clear();
            var deck = Object.FindAnyObjectByType<BridgeDeck>();
            deck.Landed += landed.Add;
            Assert.That(deck.Built && deck.Settled);
            for (var i = 0; i < 30; i++) yield return null;
            Assert.That(landed, Is.Empty, "A finished bridge returns quietly");
        }

        [UnityTest]
        public IEnumerator TheTunePlaysOnceRestsAndStaysOffWhenChosen()
        {
            var tune = Source("Music");
            Assert.That(tune.isPlaying, Is.False, "The forest comes first");
            Assert.That(tune.loop, Is.False);
            for (var i = 0; i < 180; i++) yield return null;
            Assert.That(tune.isPlaying);
            var usual = tune.volume;
            Assert.That(usual, Is.GreaterThan(0.1f));
            yield return Tap("Explore");
            yield return Tap("Pause");
            Assert.That(tune.isPlaying, Is.False);
            yield return Tap("Resume");
            Assert.That(tune.isPlaying);
            tune.Stop();
            for (var i = 0; i < 300; i++) yield return null;
            Assert.That(tune.isPlaying, Is.False, "Rests between tunes");

            yield return Tap("Settings");
            yield return Tap("Sound tab");
            yield return Slide("Music level", 0.6f, 0.8f);
            for (var i = 0; i < 3; i++) yield return null;
            Assert.That(tune.isPlaying, "Moving the level lets the child hear it");
            yield return Slide("Music level", 0.8f, 0);
            Assert.That(tune.isPlaying, Is.False);
            Assert.That(Source("River").isPlaying, "Music off leaves the forest alone");
            yield return Tap("Done");
            for (var i = 0; i < 60; i++) yield return null;
            Assert.That(tune.isPlaying, Is.False);
        }

        IEnumerator OpenPlan(BridgeSession session, bool readAloud = true)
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

        static BridgeSession NewPlan() => new BridgeSession().Uncover().Talk().Accept().OpenBoard(
            EqualGroupsDefinition.Parse(File.ReadAllText(Path.Combine(Application.dataPath, "Zuppi", "Content", "equal-groups.json"))));

        static readonly string[] Names =
        {
            "choose-plan", "count", "other-bundles", "same-number", "one-bundle-two-bundles", "one-bundle-three-bundles",
            "add-two-bundles", "add-three-bundles", "answer-two-bundles", "answer-three-bundles"
        };

        // Stand-in recordings, silent and long enough to outlast a test's steps.
        static void Record(Scene scene, LoadSceneMode mode) =>
            SetLines(System.Array.ConvertAll(Names, name => AudioClip.Create(name, 1323000, 1, 44100, false)));

        [UnityTest]
        public IEnumerator EachNewLineIsReadOnceUnlessTheChildTurnsItOff()
        {
            SceneManager.sceneLoaded += Record;
            try
            {
                yield return OpenPlan(NewPlan());
                var voice = Source("Voice");
                void Reads(string line)
                {
                    Assert.That(voice.isPlaying, line);
                    Assert.That(voice.clip.name, Is.EqualTo(line));
                }
                Reads("choose-plan");
                yield return Tap("Plan 2");
                Reads("count");
                // The words stay the same, so the line is neither cut off nor started again.
                voice.Stop();
                yield return Tap("Answer 1");
                Assert.That(voice.isPlaying, Is.False, "Choosing a number does not repeat the words");
                yield return Tap("Listen");
                Reads("count");
                yield return Tap("Change plan");
                Reads("choose-plan");
                yield return Tap("Plan 2");
                Reads("count");
                yield return Tap("Hint");
                Reads("one-bundle-three-bundles");
                yield return Tap("Leave");
                Assert.That(voice.isPlaying, Is.False);

                // Returning, also after a relaunch, reads the waiting words again.
                yield return OpenPlan(NewPlan().ChoosePlan("three-bundles").Hint());
                voice = Source("Voice");
                Reads("one-bundle-three-bundles");

                // Turning it off from Pause silences the frozen line, and is kept.
                yield return Tap("Pause");
                yield return Tap("Settings");
                foreach (var choice in new[] { "150%", "Large", "Words tab" }) yield return Tap(choice);
                CheckLabels();
                yield return Tap("Off");
                yield return Tap("Done");
                yield return Tap("Resume");
                Assert.That(voice.isPlaying, Is.False);
                yield return Tap("Show me");
                Assert.That(voice.isPlaying, Is.False);
                yield return Tap("Listen");
                Reads("answer-three-bundles");

                yield return Launch();
                yield return Tap("Explore");
                yield return Tap("Answer");
                voice = Source("Voice");
                Assert.That(voice.isPlaying, Is.False, "The choice survives a relaunch");
                yield return Tap("Pause");
                yield return Tap("Settings");
                yield return Tap("Words tab");
                yield return Tap("On");
                yield return Tap("Done");
                yield return Tap("Resume");
                Assert.That(voice.isPlaying, Is.False, "Only new words are read");
            }
            finally
            {
                SceneManager.sceneLoaded -= Record;
            }
        }

        static bool Lit(string words) => GameObject.Find(words + " light");

        [UnityTest]
        public IEnumerator SpokenWordsLightUpAndAreWrittenUnlessTheChildTurnsSubtitlesOff()
        {
            SceneManager.sceneLoaded += Record;
            try
            {
                yield return OpenPlan(NewPlan());
                Assert.That(Lit("Question"));
                Assert.That(Lit("Cue"), Is.False);
                yield return Tap("Plan 2");
                Assert.That(Lit("Question") && Lit("Cue"), "Both sentences are spoken");
                Source("Voice").Stop();
                yield return null;
                Assert.That(Lit("Question") || Lit("Cue"), Is.False, "The light goes out with the voice");
                yield return Tap("Hint");
                Assert.That(Lit("Cue"));
                Assert.That(Lit("Question"), Is.False);
                yield return Tap("Hint");
                const string written = "4 + 4 + 4 = ?", spoken = "What's four plus four plus four?";
                Assert.That(Words("Cue"), Does.StartWith(written).And.EndWith(spoken));
                CheckLabels();

                yield return Tap("Pause");
                yield return Tap("Settings");
                foreach (var choice in new[] { "150%", "Large", "Words tab" }) yield return Tap(choice);
                CheckLabels();
                yield return Tap("Done");
                yield return Tap("Resume");
                Assert.That(Lit("Cue"), "Resume finishes the line");
                Assert.That(GameObject.Find("Cue").GetComponent<Text>().preferredWidth,
                    Is.LessThan(GameObject.Find("Cue").GetComponent<RectTransform>().rect.width), "Fits one line at the largest size");
                CheckLabels();

                yield return Tap("Pause");
                yield return Tap("Settings");
                yield return Tap("Words tab");
                yield return Tap("Subtitles off");
                yield return Tap("Done");
                yield return Tap("Resume");
                Assert.That(Words("Cue"), Is.EqualTo(written));
                Assert.That(Source("Voice").isPlaying, "Subtitles leave the voice alone");
                Assert.That(Lit("Cue"), Is.False);
                Assert.That(Saved().Preferences.Subtitles, Is.False);

                yield return Launch();
                yield return Tap("Explore");
                yield return Tap("Answer");
                Assert.That(Words("Cue"), Is.EqualTo(written), "The choice survives a relaunch");
                Assert.That(Lit("Cue"), Is.False);
            }
            finally
            {
                SceneManager.sceneLoaded -= Record;
            }
        }

        [UnityTest]
        public IEnumerator WordsLightUpWithTheVoiceTurnedDownToOff()
        {
            SceneManager.sceneLoaded += Record;
            try
            {
                var store = new SaveStore(folder, _ => true);
                store.Load(out var save);
                save.Preferences.VoiceVolume = 0;
                Assert.That(store.Save(save));
                yield return OpenPlan(NewPlan());
                Assert.That(Lit("Question"));
            }
            finally
            {
                SceneManager.sceneLoaded -= Record;
            }
        }

        [UnityTest]
        public IEnumerator ASilentVoiceLeavesTheForestSoundsAlone()
        {
            SceneManager.sceneLoaded += Record;
            try
            {
                var store = new SaveStore(folder, _ => true);
                store.Load(out var save);
                save.Preferences.VoiceVolume = 0;
                Assert.That(store.Save(save));
                yield return OpenPlan(NewPlan());
                var board = Object.FindAnyObjectByType<BoardVoice>();
                Assert.That(Source("Voice").volume, Is.Zero);
                Assert.That(board.Speaking, Is.False);
                board.SetVolume(10);
                Assert.That(board.Speaking);
            }
            finally
            {
                SceneManager.sceneLoaded -= Record;
            }
        }

        [UnityTest]
        public IEnumerator ListenReadsTheWordsOnTheBoardWithoutCountingAsAHint()
        {
            SceneManager.sceneLoaded += Record;
            try
            {
                yield return OpenPlan(NewPlan(), readAloud: false);
                var voice = Source("Voice");
                IEnumerator Hear(string line)
                {
                    Assert.That(voice.isPlaying, Is.False, "Speaks only when asked");
                    yield return Tap("Listen");
                    Assert.That(voice.isPlaying);
                    Assert.That(voice.clip.name, Is.EqualTo(line));
                    CheckLabels();
                }
                yield return Hear("choose-plan");
                yield return Tap("Plan 2");
                yield return Hear("count");
                yield return Tap("Answer 1");
                Assert.That(voice.isPlaying, "Choosing a number leaves the words, and the voice, as they are");
                yield return Tap("Pause");
                Assert.That(voice.isPlaying, Is.False);
                yield return Tap("Resume");
                Assert.That(voice.isPlaying, "Resume finishes the line");
                Assert.That(voice.clip.name, Is.EqualTo("count"));
                yield return Tap("Hint");
                yield return Hear("one-bundle-three-bundles");
                yield return Tap("Hint");
                yield return Hear("add-three-bundles");
                var store = new SaveStore(folder, _ => true);
                store.Load(out var save);
                Assert.That(save.Bridge.Activity.Value.HintStep, Is.EqualTo(2), "Listening is not a hint");
                Assert.That(save.Bridge.Activity.Value.Submissions, Is.Zero);
                yield return Tap("Show me");
                yield return Hear("answer-three-bundles");
                yield return Tap("Leave");
                Assert.That(voice.isPlaying, Is.False);
            }
            finally
            {
                SceneManager.sceneLoaded -= Record;
            }
        }

        [UnityTest]
        public IEnumerator EveryLineHasItsRecordingAndTheForestStepsBackWhileItPlays()
        {
            yield return OpenPlan(NewPlan(), readAloud: false);
            var board = Object.FindAnyObjectByType<BoardVoice>();
            foreach (var line in Names)
                Assert.That(board.Has(line), line);
            for (var i = 0; i < 150; i++) yield return null;
            var river = Source("River");
            var voice = Source("Voice");
            var usual = river.volume;
            yield return Tap("Listen");
            for (var i = 0; i < 45; i++) yield return null;
            Assert.That(voice.isPlaying);
            Assert.That(river.volume, Is.LessThan(usual * 0.6f));
            for (var i = 0; i < 180; i++) yield return null;
            Assert.That(voice.isPlaying, Is.False, "Says the line once");
            Assert.That(river.volume, Is.EqualTo(usual).Within(0.01f));

            yield return Tap("Leave");
            yield return Tap("Settings");
            yield return Tap("Sound tab");
            yield return Slide("Voice level", 1, 0.5f);
            Assert.That(voice.isPlaying, "Moving the level lets the child hear it");
            Assert.That(voice.volume, Is.EqualTo(0.25f).Within(0.01f));
            Assert.That(GameObject.Find("Voice number").GetComponent<Text>().text, Is.EqualTo("5"));
            yield return Tap("Done");
            Assert.That(voice.isPlaying, Is.False);
        }

        [UnityTest]
        public IEnumerator WithoutARecordingTheBoardShowsNoListenButton()
        {
            void Clear(Scene scene, LoadSceneMode mode) =>
                SetLines();
            SceneManager.sceneLoaded += Clear;
            yield return OpenPlan(NewPlan());
            SceneManager.sceneLoaded -= Clear;
            Assert.That(GameObject.Find("Listen"), Is.Null);
            yield return Tap("Plan 1");
            Assert.That(GameObject.Find("Listen"), Is.Null);
            Assert.That(GameObject.Find("Cue").GetComponent<Text>().text, Is.Not.Empty);
        }

        [UnityTest]
        public IEnumerator AHintSavedWhilePausedIsReadOnReturn()
        {
            SceneManager.sceneLoaded += Record;
            yield return OpenPlan(NewPlan());
            SceneManager.sceneLoaded -= Record;
            yield return Tap("Plan 1");
            var block = System.IO.Path.Combine(folder, "zuppi-save.tmp");
            System.IO.Directory.CreateDirectory(block);
            yield return Tap("Hint");
            System.IO.Directory.Delete(block);
            walk.SendMessage("OnApplicationPause", true);
            yield return null;
            yield return Tap("Resume");
            var voice = Source("Voice");
            Assert.That(voice.clip.name, Is.EqualTo("one-bundle-two-bundles"));
            Assert.That(voice.isPlaying);
        }

        [UnityTest]
        public IEnumerator OneMissingRecordingDoesNotStopTheGame()
        {
            void Lose(Scene scene, LoadSceneMode mode) => SetLines(null, AudioClip.Create("count", 4800, 1, 48000, false));
            SceneManager.sceneLoaded += Lose;
            yield return OpenPlan(NewPlan());
            SceneManager.sceneLoaded -= Lose;
            Assert.That(GameObject.Find("Listen"), Is.Null, "This line is missing");
            yield return Tap("Plan 1");
            Assert.That(GameObject.Find("Listen"), Is.Not.Null);
        }

        [UnityTest]
        public IEnumerator TheForestStillWorksWithoutItsSounds()
        {
            // Lose a sound before the scene starts, as a damaged install would.
            void Lose(Scene scene, LoadSceneMode mode)
            {
                Object.DestroyImmediate(Object.FindAnyObjectByType<ForestSounds>().transform.Find("Sounds/River").gameObject);
                SetLines();
            }

            SceneManager.sceneLoaded += Lose;
            LogAssert.Expect(LogType.Warning, "Check the forest sounds. Playing without them.");
            yield return Launch();
            SceneManager.sceneLoaded -= Lose;
            yield return Tap("Settings");
            yield return Tap("Sound tab");
            Assert.That(GameObject.Find("Sounds level"), Is.Null, "No level to choose without sounds");
            Assert.That(GameObject.Find("Voice level"), Is.Null, "No level to choose without recordings");
            Assert.That(GameObject.Find("Words tab"), Is.Null, "Nothing to read without recordings");
            Assert.That(GameObject.Find("Music level"), Is.Not.Null);
            CheckLabels();
            yield return Tap("Done");
            yield return Tap("Explore");
            StandAt(GameObject.Find("Covered planks").transform.position - Vector3.forward * 1.8f);
            yield return null;
            yield return Tap("Interact");
            Assert.That(GameObject.Find("Discovery"), Is.Not.Null);
        }
    }
}
