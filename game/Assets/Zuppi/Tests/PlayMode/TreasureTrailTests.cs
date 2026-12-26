using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Zuppi.Rules;
using Zuppi.Rules.Learning;
using Zuppi.Saves;

namespace Zuppi.Exploration.Tests
{
    public class TreasureTrailTests : ForestPlay
    {
        static TreasureSession Fresh() => new TreasureSession(FollowCluesDefinition.Parse(
            File.ReadAllText(Path.Combine(Application.dataPath, "Zuppi", "Content", "follow-clues.json"))));

        // The bridge is finished and this many clues are solved. The next one is in hand unless a trail has just ended.
        IEnumerator Across(int solved = -1, System.Func<GameSnapshot, GameSnapshot> change = null)
        {
            var store = new SaveStore(folder, _ => true);
            store.Load(out var save);
            save.Bridge = NewPlan().ChoosePlan("two-bundles").ShowMe().Build().Record;
            var session = Fresh();
            if (solved >= 0) session = session.FindNote().Follow();
            for (var i = 0; i < solved; i++) session = session.Try(session.Next.Spot.Id).Follow();
            save.Treasure = session.Record;
            if (change != null) save = change(save);
            Assert.That(store.Save(save));
            yield return Launch();
            yield return Tap("Explore");
        }

        static GameSnapshot Quiet(GameSnapshot save)
        {
            save.Preferences.ReadAloud = false;
            return save;
        }

        // Stands in front of a place, facing it.
        IEnumerator Go(string place, string verb)
        {
            var at = GameObject.Find("Treasure trail").transform.Find(place);
            StandAt(at.position - Vector3.forward * 1.7f);
            yield return null;
            yield return null;
            Assert.That(GameObject.Find("Interact"), Is.Not.Null, place + " cannot be reached");
            Assert.That(Verb(), Is.EqualTo(verb));
            yield return Tap("Interact");
        }

        static IEnumerator Until(string name)
        {
            for (var i = 0; i < 90 && !GameObject.Find(name); i++) yield return null;
            Assert.That(GameObject.Find(name), Is.Not.Null, name + " never appeared");
        }

        static ClueSpotView Spot(string id) => Object.FindObjectsByType<ClueSpotView>(FindObjectsSortMode.None).First(spot => spot.Id == id);
        static bool Seen(string name) => GameObject.Find(name) != null;

        [UnityTest]
        public IEnumerator TheBridgeLeadsToATrailWithATreasureAtItsEnd()
        {
            yield return Across(change: Quiet);
            Assert.That(Words("Goal"), Is.EqualTo("Look in the basket across the bridge."));
            Assert.That(Seen("NoteScroll"));
            yield return Visit("RiverKeeper", "Talk");
            Assert.That(Words("Observation"), Does.Contain("basket"));
            CheckLabels();
            yield return Tap("Back");

            yield return Go("Note basket", "Read");
            Assert.That(Saved().Treasure.FoundNote);
            yield return Tap("Back");
            Assert.That(Seen("Goal"), Is.False, "Later leaves the child to explore");
            yield return Go("Round door and bird", "Knock");
            Assert.That(Words("Observation"), Does.StartWith("A tiny door"));
            yield return Tap("Back");
            Assert.That(Saved().Treasure.Results, Is.Empty, "Exploring is not an answer");

            yield return Go("Note basket", "Read");
            yield return Tap("Answer");
            Assert.That(Words("Clue title"), Is.EqualTo("Clue 1 of 3"));
            Assert.That(Words("Clue"), Is.EqualTo("Open the round door with a bird on top."));
            Assert.That(Seen("Stick"), Is.False);
            CheckLabels();
            yield return Tap("Go and look");
            Assert.That(Words("Goal"), Is.EqualTo("Clue 1 of 3"));
            CheckLabels();
            yield return Tap("Read clue");
            Assert.That(Words("Clue"), Does.StartWith("Open the round door"));
            yield return Tap("Go and look");

            yield return Go("Round door and bird", "Knock");
            Assert.That(Saved().Treasure.Results.Length, Is.EqualTo(1), "Saved before the next clue shows");
            Assert.That(Seen("Clue title"), Is.False, "Nothing covers the opening door yet");
            yield return Until("Clue title");
            Assert.That(Words("Clue title"), Is.EqualTo("Clue 2 of 3"));
            Assert.That(Words("Clue help"), Is.EqualTo("You found the next clue!"));
            Assert.That(Spot("door.round-bird").Opened);
            yield return Tap("Go and look");
            yield return Go("Turtle by the river", "Look");
            yield return Until("Clue title");
            yield return Tap("Go and look");

            Assert.That(Part("Trail patch").gameObject.activeSelf, Is.False);
            yield return Go("Leaves by the mushrooms", "Dig");
            Assert.That(Seen("TreasureLantern"));
            yield return Until("Discovery");
            Assert.That(Words("Observation"), Is.EqualTo("You found the winged lantern! This patch is for your backpack."));
            Assert.That(GameObject.Find("Reward").GetComponent<Image>().sprite.name, Is.EqualTo("TrailPatch"));
            CheckLabels();
            Assert.That(Part("Trail patch").gameObject.activeSelf);
            Assert.That(Saved().Treasure.OwnedRewardId, Is.EqualTo("patch.trail"));
            Assert.That(Saved().Treasure.Results.Select(result => result.Outcome), Is.All.EqualTo(Outcome.Independent));
            yield return Tap("Back");
            Assert.That(Words("Observation"), Is.EqualTo("There's another note in the chest. Follow it now?"));
            CheckLabels();
            yield return Tap("Back");
            Assert.That(Seen("Goal"), Is.False);

            // The wood remembers.
            yield return Launch();
            Assert.That(Spot("leaves.mushrooms").Opened && Spot("leaves.mushrooms").Settled);
            Assert.That(Part("Trail patch").gameObject.activeSelf);
            yield return Tap("Explore");
            yield return Go("Leaves by the mushrooms", "Look");
            Assert.That(Words("Observation"), Is.EqualTo("This is where we found the winged lantern!"));
            yield return Tap("Back");
            yield return Go("Note basket", "Read");
            yield return Tap("Answer");
            Assert.That(Words("Clue"), Does.StartWith("Find a stone shaped like a frog."));
        }

        [UnityTest]
        public IEnumerator AWrongPlacePointsToTheWordAndHelpKeepsTheTreasure()
        {
            yield return Across(0, Quiet);
            yield return Go("Round door and lantern", "Knock");
            Assert.That(Words("Clue help"), Is.EqualTo("Not this one. Look at the big word."));
            Assert.That(Words("Clue"), Does.Contain(">bird</color>").And.Not.Contain(">round<"));
            Assert.That(Saved().Treasure.Following.Value.Tried, Is.EqualTo(new[] { "door.round-lantern" }));
            CheckLabels();
            yield return Tap("Clue hint");
            Assert.That(Words("Clue"), Does.Contain(">bird</color>").And.Contain(">round</color>"));
            Assert.That(Seen("Clue hint"), Is.False);
            yield return Tap("Show me the place");
            Assert.That(Words("Clue help"), Is.EqualTo("Follow Zuppi to the gold ring."));
            Assert.That(Seen("Show me the place"), Is.False);
            yield return Tap("Go and look");

            var ring = GameObject.Find("Clue ring");
            Assert.That(ring, Is.Not.Null);
            var spot = Spot("door.round-bird").transform.position;
            Assert.That(Vector3.Distance(ring.transform.position, spot), Is.LessThan(1.5f));
            StandAt(new Vector3(0, 0, 21));
            for (var i = 0; i < 60; i++) yield return null;
            var friend = Object.FindAnyObjectByType<TrailCompanion>().transform;
            Assert.That(Vector3.Angle(friend.forward, Vector3.ProjectOnPlane(spot - friend.position, Vector3.up)), Is.LessThan(8), "Zuppi looks the way");

            yield return Launch();
            yield return Tap("Explore");
            Assert.That(GameObject.Find("Clue ring"), Is.Not.Null, "The help is still there after a relaunch");
            yield return Go("Round door and bird", "Knock");
            yield return Until("Clue title");
            Assert.That(GameObject.Find("Clue ring"), Is.Null);
            var result = Saved().Treasure.Results[0];
            Assert.That((result.Outcome, result.Misses, result.Heard), Is.EqualTo((Outcome.Guided, 1, false)));
        }

        [UnityTest]
        public IEnumerator ListenReadsTheClueAndIsKeptApartFromAHint()
        {
            yield return Across(0);
            var voice = Source("Voice");
            yield return Tap("Read clue");
            Assert.That((voice.clip.name, voice.isPlaying), Is.EqualTo(("clue-read", true)), "The voice explains Listen, and leaves the reading to the child");
            yield return null;
            Assert.That(Seen("Listen ring"));
            yield return Tap("Listen to clue");
            Assert.That((voice.clip.name, voice.isPlaying), Is.EqualTo(("clue-round-door", true)));
            yield return null;
            Assert.That(Seen("Clue light"));
            Assert.That(Seen("Listen ring"), Is.False);
            Assert.That(Saved().Treasure.Following.Value.Heard);
            Assert.That(Saved().Treasure.Following.Value.Hinted, Is.False);
            yield return Tap("Go and look");
            Assert.That(voice.isPlaying, Is.False);
            voice.clip = null;
            yield return Tap("Read clue");
            Assert.That(voice.clip, Is.Null, "One explanation is enough");
        }

        [UnityTest]
        public IEnumerator EveryClueHasARecordingAndFitsLargeTextAndControls()
        {
            var voiced = Object.FindAnyObjectByType<BoardVoice>();
            var clues = Fresh().Definition.Clues;
            foreach (var clue in clues) Assert.That(voiced.Has(ClueCard.Line(clue)), clue.Id);
            foreach (var line in new[] { "clue-read", "clue-found", "clue-missed", "clue-hinted", "clue-shown" }) Assert.That(voiced.Has(line), line);

            for (var i = 0; i < clues.Count; i++)
            {
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
                yield return Across(i, save =>
                {
                    save.Preferences.TextSize = 2;
                    save.Preferences.LargeControls = true;
                    return Quiet(save);
                });
                CheckLabels();
                yield return Tap("Read clue");
                CheckLabels();
                yield return Tap("Clue hint");
                CheckLabels();
            }
        }

        [UnityTest]
        public IEnumerator AFailedSaveKeepsTheClueAndRetryFindsIt()
        {
            yield return Across(0, Quiet);
            var draft = BlockWrites();
            yield return Go("Round door and bird", "Knock");
            Assert.That(Words("Observation"), Is.EqualTo("We couldn't save yet."));
            Assert.That(Spot("door.round-bird").Opened, Is.False, "Nothing opens before it is safe");
            Directory.Delete(draft);
            yield return Tap("Answer");
            yield return Until("Clue title");
            Assert.That(Words("Clue title"), Is.EqualTo("Clue 2 of 3"));
            Assert.That(Saved().Treasure.Results.Length, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator HelpThatCouldNotBeSavedReturnsWithItsCard()
        {
            yield return Across(0, Quiet);
            yield return Tap("Read clue");
            var draft = BlockWrites();
            yield return Tap("Clue hint");
            Assert.That(Words("Observation"), Is.EqualTo("We couldn't save yet."));
            yield return Tap("Back");
            Assert.That(Seen("Clue title"), Is.False);
            Assert.That(Seen("Stick"), "The child can go on exploring");
            Directory.Delete(draft);
            yield return Tap("Save again");
            Assert.That(Words("Clue"), Does.Contain(">round</color>"));
            Assert.That(Saved().Treasure.Following.Value.Hinted);
        }

        [UnityTest]
        public IEnumerator PauseHoldsTheCardAndLeavingTheAppLosesNothing()
        {
            yield return Across(1, Quiet);
            yield return Tap("Read clue");
            yield return Tap("Clue hint");
            yield return Tap("Pause");
            Assert.That(Seen("Clue title"), Is.False);
            yield return Tap("Resume");
            Assert.That(Words("Clue"), Does.Contain(">turtle</color>"));
            Assert.That(Seen("Stick"), Is.False);
            yield return Launch();
            yield return Tap("Explore");
            Assert.That(Words("Goal"), Is.EqualTo("Clue 2 of 3"));
            yield return Tap("Read clue");
            Assert.That(Words("Clue"), Does.Contain(">turtle</color>"));
        }

        [UnityTest]
        public IEnumerator AllThreeTreasuresCanBeFoundInOneGoWithReducedEffectsAndNoSound()
        {
            yield return Across(change: save =>
            {
                save.Preferences.ReducedEffects = save.Preferences.SimpleScreen = true;
                save.Preferences.MusicVolume = save.Preferences.EffectsVolume = save.Preferences.VoiceVolume = 0;
                return save;
            });
            yield return Go("Note basket", "Read");
            var names = Object.FindObjectsByType<ClueSpotView>(FindObjectsSortMode.None).ToDictionary(spot => spot.Id, spot => spot.name);
            var clues = Fresh().Definition.Clues;
            for (var i = 0; i < clues.Count; i++)
            {
                if (i % 3 == 0) yield return Tap("Answer");
                yield return Tap("Go and look");
                var id = clues[i].Spot.Id;
                yield return Go(names[id], id.StartsWith("door") ? "Knock" : id.StartsWith("leaves") ? "Dig" : "Look");
                Assert.That(Spot(id).Settled, "Reduced effects shows the result at once");
                if (i % 3 == 2) yield return Tap("Back");
            }
            Assert.That(Seen("Discovery"), Is.False, "Nothing more is asked");
            Assert.That(Seen("Goal"), Is.False);
            Assert.That(new[] { "TreasureLantern", "TreasureShell", "TreasureBell" }.All(Seen));
            Assert.That(Saved().Treasure.Results.Length, Is.EqualTo(9));
            yield return Visit("RiverKeeper", "Talk");
            Assert.That(Words("Observation"), Is.EqualTo("You found every treasure in the wood!"));
        }

        [UnityTest]
        public IEnumerator EveryPlaceCanBeReachedOnFootAndNobodyWalksIntoTheRiver()
        {
            yield return Across(change: save =>
            {
                save.Preferences.TapToWalk = true;
                return Quiet(save);
            });
            yield return null;
            var guide = Object.FindAnyObjectByType<TrailGuide>();
            var map = (TrailMap)typeof(TrailGuide).GetField("map", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(guide);
            var route = new System.Collections.Generic.List<Vector2>();
            var start = new Vector2(0, 10.7f);
            foreach (var spot in Object.FindObjectsByType<ClueSpotView>(FindObjectsSortMode.None))
            {
                var goal = new Vector2(spot.transform.position.x, spot.transform.position.z);
                Assert.That(map.Route(start, goal, route, 1.6f), spot.name);
                Assert.That((route[^1] - goal).magnitude, Is.LessThan(1.75f), spot.name + " cannot be reached");
            }
            // Head for places outside the wood. Every walk has to end on the visible bank.
            foreach (var goal in new[] { new Vector2(-30, 30), new Vector2(20, 24), new Vector2(20, 34), new Vector2(0, 60), new Vector2(12, 58) })
            {
                Assert.That(map.Route(start, goal, route));
                var end = route[^1];
                Assert.That(end.x, Is.InRange(-13, 6.5f), $"{goal} leads to {end}");
                Assert.That(end.y, Is.LessThan(39.4f), $"{goal} leads to {end}");
                var bend = 6.4f + 3 * Mathf.Sin((end.y - 18) * 0.13f) + (end.y - 18) * 0.06f;
                if (end.y > 18) Assert.That(bend - end.x, Is.GreaterThan(3.4f), $"{end} is in the river");
            }
        }

        [UnityTest]
        public IEnumerator BothPathsLeadToTheWaterfallView([Values(false, true)] bool river)
        {
            yield return Across(change: Quiet);
            pad = InputSystem.AddDevice<Gamepad>();
            StandAt(new Vector3(0, 0, 10.7f));
            var path = river
                ? new[] { new Vector2(0, 20.5f), new Vector2(2.1f, 24), new Vector2(3.3f, 28), new Vector2(3, 32), new Vector2(1, 35.2f), new Vector2(-2.4f, 36.4f) }
                : new[] { new Vector2(0, 20.5f), new Vector2(-3.6f, 23.2f), new Vector2(-6.7f, 26), new Vector2(-8.2f, 30), new Vector2(-7.2f, 34), new Vector2(-2.4f, 36.4f) };
            foreach (var corner in path)
            {
                for (var i = 0; i < 240; i++)
                {
                    var way = corner - new Vector2(player.position.x, player.position.z);
                    if (way.magnitude < 0.5f) break;
                    Aim(way);
                    yield return null;
                }
                Assert.That(Vector2.Distance(corner, new Vector2(player.position.x, player.position.z)), Is.LessThan(0.5f), "Stuck before " + corner);
            }
            Move(Vector2.zero);
            yield return null;
            Assert.That(player.position.y, Is.EqualTo(0).Within(0.1f));
            Assert.That(Saved().Landmark, Is.EqualTo("falls"), "A child can come back to this spot");
        }

        [UnityTest]
        public IEnumerator WithoutItsCluesTheWoodIsStillAPlaceToExplore()
        {
            yield return Across(1, Quiet);
            var before = Saved().Treasure;
            var story = Object.FindAnyObjectByType<TreasureStory>();
            typeof(TreasureStory).GetField("content", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(story, null);
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("treasure trail is closed"));
            typeof(TreasureStory).GetField("definition", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(story, null);
            typeof(TreasureStory).GetMethod("ReadContent", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(story, null);
            story.Restore(before);
            story.Refresh();
            yield return Go("Frog by the river", "Look");
            Assert.That(Words("Observation"), Is.EqualTo("What a nice place!"));
            yield return Tap("Back");
            Assert.That(Saved().Treasure, Is.EqualTo(before), "The saved trail waits for its clues");
        }
    }
}
