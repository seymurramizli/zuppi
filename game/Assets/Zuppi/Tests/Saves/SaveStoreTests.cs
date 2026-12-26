using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Zuppi.Rules;
using Zuppi.Rules.Learning;

namespace Zuppi.Saves.Tests
{
    public class SaveStoreTests
    {
        string folder;
        EqualGroupsDefinition definition;

        [SetUp]
        public void Begin()
        {
            folder = Path.Combine(Path.GetTempPath(), "zuppi-saves-" + Guid.NewGuid().ToString("N"));
            definition = EqualGroupsDefinition.Parse(File.ReadAllText(Bundled));
        }

        [TearDown]
        public void Clean()
        {
            if (File.Exists(folder)) File.Delete(folder);
            if (!Directory.Exists(folder)) return;
            Allow(folder);
            Directory.Delete(folder, true);
        }

        static string Bundled => Path.Combine(Application.dataPath, "Zuppi", "Content", "equal-groups.json");
        string A => Path.Combine(folder, "zuppi-save-a.json");
        string B => Path.Combine(folder, "zuppi-save-b.json");
        SaveStore Store() => new SaveStore(folder, save => BridgeSession.TryResume(definition, save.Bridge, out _),
            save => BridgeSession.Supports(save.Bridge));

        static void Block(string path) => Mode("000", path);
        static void Allow(string path) => Mode("755", path);

        static void Mode(string mode, string path)
        {
            if (Application.platform == RuntimePlatform.WindowsEditor) return;
            using var change = Process.Start(new ProcessStartInfo("/bin/chmod", $"{mode} \"{path}\"") { UseShellExecute = false });
            change.WaitForExit();
            Assert.That(change.ExitCode, Is.Zero);
        }

        // Fills both slots. The newer one is B, with an unfinished plan.
        void PlayTwice()
        {
            var store = Store();
            store.Load(out _);
            Assert.That(store.Save(With(new BridgeSession().Uncover())));
            Assert.That(store.Save(With(Pending())));
        }

        static string Edit(string file, string original, string altered)
        {
            var text = File.ReadAllText(file);
            var changed = text.Replace(original, altered);
            Assert.That(changed, Is.Not.EqualTo(text));
            File.WriteAllText(file, changed);
            return changed;
        }

        static GameSnapshot With(BridgeSession session) => new GameSnapshot
        {
            Avatar = new AvatarChoice { Skin = "skin.5", Style = "style.curls", Hair = "hair.midnight", Outfit = "outfit.honey" },
            Preferences = new Preferences { TextSize = 2, LargeControls = true, CameraSpeed = 0, ReducedEffects = true, 
                MusicVolume = 2, EffectsVolume = 3, VoiceVolume = 4, TapToWalk = true, SimpleScreen = true },
            Landmark = "planks",
            Bridge = session.Record,
            Treasure = TreasureSession.NewRecord
        };

        BridgeSession Pending() => new BridgeSession().Uncover().Talk().Accept().OpenBoard(definition)
            .ChoosePlan("three-bundles").Select(7).Check().Hint().Select(12);

        [Test]
        public void TheBundledActivityMatchesTheReviewedFixture() =>
            Assert.That(File.ReadAllText(Bundled), Is.EqualTo(File.ReadAllText(
                Path.Combine(Application.dataPath, "..", "..", "docs", "examples", "equal-groups.json"))));

        [Test]
        public void FirstLaunchStartsFreshWithoutWriting()
        {
            Assert.That(Store().Load(out var fresh), Is.EqualTo(LoadStatus.FirstLaunch));
            Assert.That(fresh.Avatar, Is.Null);
            Assert.That(fresh.Preferences.CameraSpeed, Is.EqualTo(1));
            Assert.That(Directory.Exists(folder), Is.False);
        }

        [Test]
        public void EveryFieldSurvivesARelaunchMidActivity()
        {
            var store = Store();
            store.Load(out _);
            var before = With(Pending());
            Assert.That(store.Save(before));
            Assert.That(Store().Load(out var after), Is.EqualTo(LoadStatus.Loaded));
            before.Generation = 1;
            Assert.That(after, Is.EqualTo(before));
            Assert.That(BridgeSession.TryResume(definition, after.Bridge, out var session));
            var built = session.Check().Build();
            Assert.That(built.Mission.OwnedRewardId, Is.EqualTo("patch.bridge"));
            Assert.That(built.Activity.Record.Outcome, Is.EqualTo(Outcome.Hinted));
        }

        [Test]
        public void ADamagedLatestSaveFallsBackToThePreviousOne()
        {
            var store = Store();
            store.Load(out _);
            store.Save(With(new BridgeSession()));
            store.Save(With(new BridgeSession().Uncover()));
            File.WriteAllBytes(B, File.ReadAllBytes(B).Take(60).ToArray());
            var again = Store();
            Assert.That(again.Load(out var previous), Is.EqualTo(LoadStatus.Recovered));
            Assert.That(previous.Bridge.FoundStack, Is.False);

            // The good slot stays while the damaged one is replaced.
            var good = File.ReadAllText(A);
            Assert.That(again.Save(With(new BridgeSession().Uncover())));
            Assert.That(File.ReadAllText(A), Is.EqualTo(good));
            Assert.That(Store().Load(out var latest), Is.EqualTo(LoadStatus.Loaded));
            Assert.That(latest.Bridge.FoundStack);
        }

        [Test]
        public void AnUnfinishedDraftIsIgnored()
        {
            var store = Store();
            store.Load(out _);
            store.Save(With(new BridgeSession().Uncover()));
            File.WriteAllText(Path.Combine(folder, "zuppi-save.tmp"), "{ \"schema");
            var again = Store();
            Assert.That(again.Load(out var kept), Is.EqualTo(LoadStatus.Loaded));
            Assert.That(kept.Bridge.FoundStack);
            Assert.That(again.Save(kept));
        }

        [Test]
        public void UnreadableAndNewerSavesAreNeverReplaced()
        {
            Directory.CreateDirectory(folder);
            foreach (var text in new[] { "not a save", "{}", "{\"schemaVersion\": 3}" })
            {
                File.WriteAllText(A, text);
                var store = Store();
                Assert.That(store.Load(out _), Is.EqualTo(LoadStatus.Unreadable));
                Assert.That(store.Save(With(new BridgeSession())), Is.False);
                Assert.That(File.ReadAllText(A), Is.EqualTo(text));
                Assert.That(File.Exists(B), Is.False);
            }

            // One readable slot does not justify writing over a newer one.
            File.Delete(A);
            var older = Store();
            older.Load(out _);
            older.Save(With(new BridgeSession()));
            File.WriteAllText(B, "{\"schemaVersion\": 3}");
            Assert.That(Store().Load(out _), Is.EqualTo(LoadStatus.Unreadable));
        }

        [Test]
        public void ARewardWithoutAFinishedBridgeIsRejected()
        {
            var store = Store();
            store.Load(out _);
            store.Save(With(new BridgeSession().Uncover()));
            File.WriteAllText(A, File.ReadAllText(A).Replace("\"ownedReward\": null", "\"ownedReward\": \"patch.bridge\""));
            Assert.That(File.ReadAllText(A), Does.Contain("patch.bridge"));
            Assert.That(Store().Load(out _), Is.EqualTo(LoadStatus.Unreadable));
        }

        // A phone that played the silent version keeps its adventure.
        [Test]
        public void ASaveFromBeforeSoundStillLoads()
        {
            var store = Store();
            store.Load(out _);
            store.Save(With(Pending()));
            var text = File.ReadAllText(A);
            var older = System.Text.RegularExpressions.Regex.Replace(text, ",\\s*\"((music|effects|voice)Volume\": \\d|(readAloud|tapToWalk|subtitles|simpleScreen)\": (true|false))", "");
            Assert.That(older, Is.Not.EqualTo(text));
            File.WriteAllText(A, older);
            Assert.That(Store().Load(out var kept), Is.EqualTo(LoadStatus.Loaded));
            Assert.That(older, Does.Not.Contain("Volume").And.Not.Contain("readAloud").And.Not.Contain("tapToWalk")
                .And.Not.Contain("subtitles").And.Not.Contain("simpleScreen"));
            Assert.That(kept.Preferences.ReadAloud, "Reads aloud unless the child chose otherwise");
            Assert.That(kept.Preferences.TapToWalk, Is.False, "The stick stays until someone chooses Tap");
            Assert.That(kept.Preferences.Subtitles, "Spoken words are shown unless the child chose otherwise");
            Assert.That(kept.Preferences.SimpleScreen, Is.False);
            Assert.That(kept.Preferences.MusicVolume, Is.EqualTo(Preferences.Default.MusicVolume));
            Assert.That(kept.Preferences.EffectsVolume, Is.EqualTo(Preferences.Default.EffectsVolume));
            Assert.That(kept.Preferences.VoiceVolume, Is.EqualTo(Preferences.Default.VoiceVolume));
            Assert.That(kept.Preferences.TextSize, Is.EqualTo(2));
            Assert.That(kept.Bridge.Activity.Value.Selection, Is.EqualTo(12));
        }

        static FollowCluesDefinition Clues() => FollowCluesDefinition.Parse(File.ReadAllText(
            Path.Combine(Application.dataPath, "Zuppi", "Content", "follow-clues.json")));

        // The phone that finished the bridge first keeps it, and finds the wood waiting.
        [Test]
        public void ASaveFromBeforeTheTreasureTrailStillLoads()
        {
            var store = Store();
            store.Load(out _);
            store.Save(With(Pending().Check().Build()));
            var text = File.ReadAllText(A);
            var start = text.LastIndexOf(",", text.IndexOf("\"treasure\"", StringComparison.Ordinal), StringComparison.Ordinal);
            File.WriteAllText(A, text.Substring(0, start).Replace("\"schemaVersion\": 2", "\"schemaVersion\": 1") + "\n}");
            var again = Store();
            Assert.That(again.Load(out var kept), Is.EqualTo(LoadStatus.Loaded));
            Assert.That(kept.Bridge.OwnedRewardId, Is.EqualTo("patch.bridge"));
            Assert.That(kept.Treasure, Is.EqualTo(TreasureSession.NewRecord));
            Assert.That(TreasureSession.TryResume(Clues(), kept.Treasure, out _));
            Assert.That(again.Save(kept));
            Assert.That(File.ReadAllText(B), Does.Contain("\"schemaVersion\": 2"));
        }

        [Test]
        public void TheTreasureTrailSurvivesARelaunch()
        {
            var trail = new TreasureSession(Clues()).FindNote().Follow().Try("door.square-bird").Hear().Try("door.round-bird")
                .Try("stone.frog-river").Try("stone.turtle-tree").Hint();
            var before = With(Pending().Check().Build());
            before.Treasure = trail.Record;
            var store = Store();
            store.Load(out _);
            Assert.That(store.Save(before));
            Assert.That(Store().Load(out var after), Is.EqualTo(LoadStatus.Loaded));
            before.Generation = 1;
            Assert.That(after, Is.EqualTo(before));
            Assert.That(TreasureSession.TryResume(Clues(), after.Treasure, out var session));
            Assert.That((session.Clue.Missed, session.Results[0].Heard, session.Results[0].Misses), Is.EqualTo(("river", true, 1)));

            // Version 2 always writes the trail, so a save without it is damaged.
            var text = File.ReadAllText(A);
            foreach (var (original, altered) in new[] { ("\"treasure\"", "\"treasures\""), ("\"Retried\"", "\"2\""), ("\"misses\": 1", "\"misses\": \"1\""), ("\"forest.treasure-trail\"", "\"\"") })
            {
                var changed = text.Replace(original, altered);
                Assert.That(changed, Is.Not.EqualTo(text));
                Assert.That(() => SnapshotCodec.Read(Encoding.UTF8.GetBytes(changed)), Throws.TypeOf<FormatException>(), altered);
            }
        }

        [TestCase("\"effectsVolume\": 3", "\"effectsVolume\": 11")]
        [TestCase("\"musicVolume\": 2", "\"musicVolume\": -1")]
        [TestCase("\"voiceVolume\": 4", "\"voiceVolume\": \"4\"")]
        [TestCase("\"readAloud\": false", "\"readAloud\": 0")]
        [TestCase("\"tapToWalk\": true", "\"tapToWalk\": 1")]
        [TestCase("\"subtitles\": false", "\"subtitles\": 0")]
        [TestCase("\"simpleScreen\": true", "\"simpleScreen\": 1")]
        [TestCase("\"cameraSpeed\": 0", "\"cameraSpeed\": 9")]
        [TestCase("\"feedback\": \"OutlineOneGroup\"", "\"feedback\": \"3\"")]
        [TestCase("\"hintStep\": 1", "\"hintStep\": \"1\"")]
        [TestCase("\"generation\": 1", "\"generation\": 0")]
        public void AlteredFieldsAreRejected(string original, string altered)
        {
            var save = With(Pending());
            save.Generation = 1;
            var text = Encoding.UTF8.GetString(SnapshotCodec.Write(save));
            var changed = text.Replace(original, altered);
            Assert.That(changed, Is.Not.EqualTo(text));
            Assert.That(() => SnapshotCodec.Read(Encoding.UTF8.GetBytes(changed)), Throws.TypeOf<FormatException>());
        }

        [TestCase(true)]
        [TestCase(false)]
        public void ASaveFromAnotherActivityVersionIsNeverReplaced(bool newest)
        {
            PlayTwice();
            // The other slot also needs an activity, so that either can be the unsupported one.
            var store = Store();
            store.Load(out var latest);
            Assert.That(store.Save(latest));
            var odd = newest ? A : B;
            var kept = Edit(odd, "\"revision\": 1", "\"revision\": 2");
            var other = File.ReadAllText(newest ? B : A);
            var again = Store();
            Assert.That(again.Load(out var fresh), Is.EqualTo(LoadStatus.Unreadable));
            Assert.That(again.Save(fresh), Is.False);
            Assert.That(File.ReadAllText(odd), Is.EqualTo(kept));
            Assert.That(File.ReadAllText(newest ? B : A), Is.EqualTo(other));
        }

        [Test, UnityPlatform(RuntimePlatform.OSXEditor, RuntimePlatform.LinuxEditor)]
        public void ABlockedFolderIsNotAFirstLaunch()
        {
            PlayTwice();
            string a = File.ReadAllText(A), b = File.ReadAllText(B);
            Block(folder);
            var store = Store();
            Assert.That(store.Load(out var fresh), Is.EqualTo(LoadStatus.Unreadable));
            Allow(folder);
            Assert.That(store.Save(fresh), Is.False);
            Assert.That(File.ReadAllText(A), Is.EqualTo(a));
            Assert.That(File.ReadAllText(B), Is.EqualTo(b));
            Assert.That(Store().Load(out var back), Is.EqualTo(LoadStatus.Loaded));
            Assert.That(back.Bridge.Activity.Value.Selection, Is.EqualTo(12));
        }

        [Test]
        public void AnAdventureThatComesBackAfterLaunchIsNotReplaced()
        {
            PlayTwice();
            string a = File.ReadAllText(A), b = File.ReadAllText(B);
            // Storage that is not mounted looks empty.
            Directory.Move(folder, folder + "-away");
            var store = Store();
            Assert.That(store.Load(out var fresh), Is.EqualTo(LoadStatus.FirstLaunch));
            Directory.Move(folder + "-away", folder);
            Assert.That(store.Save(fresh), Is.False);
            Assert.That(store.Save(fresh), Is.False);
            Assert.That(store.Replaced);
            Assert.That(File.ReadAllText(A), Is.EqualTo(a));
            Assert.That(File.ReadAllText(B), Is.EqualTo(b));
        }

        [Test]
        public void AnAdventureThatComesBackAfterNewSavesIsNotReplaced()
        {
            PlayTwice();
            string a = File.ReadAllText(A), b = File.ReadAllText(B), away = folder + "-away";
            Directory.Move(folder, away);
            var store = Store();
            store.Load(out var fresh);
            Assert.That(store.Save(fresh) && store.Save(fresh));
            Directory.Delete(folder, true);
            Directory.Move(away, folder);
            Assert.That(store.Save(fresh), Is.False);
            Assert.That(store.Save(fresh), Is.False);
            Assert.That(File.ReadAllText(A), Is.EqualTo(a));
            Assert.That(File.ReadAllText(B), Is.EqualTo(b));
            Assert.That(store.Load(out var back), Is.EqualTo(LoadStatus.Loaded));
            Assert.That(store.Save(back), "Loading again opens it for play");
        }

        [TestCase("\"revision\": 1", "\"revision\": 0")]
        [TestCase("\"id\": \"math.equal-groups.total\"", "\"id\": null")]
        [TestCase("\"id\": \"" + Rules.Adventure.BridgeMission.Id + "\"", "\"id\": null")]
        public void ADamagedNameOrRevisionFallsBackToThePreviousSave(string original, string altered)
        {
            PlayTwice();
            Edit(B, original, altered);
            var store = Store();
            Assert.That(store.Load(out var found), Is.EqualTo(LoadStatus.Recovered));
            Assert.That(store.Save(found));
        }

        [TestCase(true)]
        [TestCase(false)]
        [UnityPlatform(RuntimePlatform.OSXEditor, RuntimePlatform.LinuxEditor)]
        public void OneBlockedSlotDoesNotStopTheOther(bool newest)
        {
            PlayTwice();
            var blocked = newest ? B : A;
            var kept = File.ReadAllText(blocked);
            Block(blocked);
            var store = Store();
            Assert.That(store.Load(out var found), Is.EqualTo(LoadStatus.Recovered));
            Assert.That(found.Bridge.FoundStack);
            found.Landmark = "bridge";
            Assert.That(store.Save(found));
            Assert.That(store.Save(found));
            Allow(blocked);
            Assert.That(File.ReadAllText(blocked), Is.EqualTo(kept));
            // What the child did since then wins once both open again.
            Assert.That(Store().Load(out var latest), Is.EqualTo(LoadStatus.Loaded));
            Assert.That(latest.Landmark, Is.EqualTo("bridge"));
        }

        [Test]
        public void AnImpossibleGenerationFallsBackAndStillSaves()
        {
            PlayTwice();
            Edit(B, "\"generation\": 2", "\"generation\": " + long.MaxValue);
            var store = Store();
            Assert.That(store.Load(out var found), Is.EqualTo(LoadStatus.Recovered));
            Assert.That(store.Save(found));
            Assert.That(Store().Load(out _), Is.EqualTo(LoadStatus.Loaded));
        }

        [Test]
        public void AFailedWriteKeepsTheLastSaveAndCanBeRetried()
        {
            var store = Store();
            store.Load(out _);
            // A file where the folder belongs makes every write fail, like full or blocked storage.
            File.WriteAllText(folder, "");
            Assert.That(store.Save(With(new BridgeSession())), Is.False);
            File.Delete(folder);
            Assert.That(store.Save(With(new BridgeSession().Uncover())));
            Assert.That(Store().Load(out var saved), Is.EqualTo(LoadStatus.Loaded));
            Assert.That(saved.Generation, Is.EqualTo(1));
        }
    }
}
