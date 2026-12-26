using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Zuppi.Rules.Learning;

namespace Zuppi.Rules.Tests
{
    public class TreasureSessionTests
    {
        static string Json => File.ReadAllText(Path.Combine(Application.dataPath, "..", "..", "docs", "examples", "follow-clues.json"));
        static FollowCluesDefinition Read() => FollowCluesDefinition.Parse(Json);

        TreasureSession start;

        [SetUp]
        public void Begin() => start = new TreasureSession(Read());

        static TreasureSession Resume(TreasureSession original)
        {
            var copy = ActivityFixture.RoundTrip(original.Record);
            Assert.That(TreasureSession.TryResume(Read(), copy, out var restored), Is.True);
            Assert.That(restored.Record, Is.EqualTo(original.Record));
            Assert.That(restored.Clue?.Missed, Is.EqualTo(original.Clue?.Missed));
            return restored;
        }

        static TreasureSession Solve(TreasureSession session, int clues)
        {
            for (var i = 0; i < clues; i++) session = session.Follow().Try(session.Next.Spot.Id);
            return session;
        }

        [Test]
        public void TheBundledCluesMatchTheReviewedFixture() => Assert.That(Json,
            Is.EqualTo(File.ReadAllText(Path.Combine(Application.dataPath, "Zuppi", "Content", "follow-clues.json"))));

        [Test]
        public void ThreeTrailsUseEveryPlaceOnce()
        {
            var clues = Read();
            Assert.That(clues.ActivityId, Is.EqualTo(TreasureSession.ActivityId));
            Assert.That(clues.Trails.Select(trail => trail.Treasure), Is.EqualTo(new[] { "lantern", "shell", "bell" }));
            Assert.That(clues.Trails.Select(trail => trail.Clues.Count), Is.All.EqualTo(3));
            Assert.That(clues.Clues.Select(clue => clue.Spot.Id), Is.EquivalentTo(clues.Spots.Select(spot => spot.Id)));
            // A chest waits at the end of each trail, so each one ends in the leaves.
            Assert.That(clues.Trails.Select(trail => trail.Clues[2].Spot.Group), Is.All.EqualTo("leaves"));
        }

        [Test]
        public void NothingStartsUntilTheChildFollowsTheNote()
        {
            Assert.That(start.Follow(), Is.SameAs(start));
            Assert.That(start.Try("door.round-bird"), Is.SameAs(start), "Exploring early changes nothing");
            Assert.That(start.Hint().ShowMe().Hear(), Is.SameAs(start));
            var found = Resume(start.FindNote());
            Assert.That(found.FindNote(), Is.SameAs(found));
            Assert.That(found.Clue, Is.Null, "Later is always possible");
            Assert.That(found.Try("door.round-bird"), Is.SameAs(found));
            var following = found.Follow();
            Assert.That(following.Follow(), Is.SameAs(following));
            Assert.That((following.Clue.Clue.Id, following.Step), Is.EqualTo(("round-door", 1)));
        }

        [TestCase("door.round-lantern", "bird")]
        [TestCase("door.square-bird", "round")]
        public void AWrongPlaceNamesTheWordThatRulesItOut(string spot, string word)
        {
            var tried = Resume(start.FindNote().Follow().Try(spot));
            Assert.That(tried.Clue.Missed, Is.EqualTo(word));
            Assert.That(tried.Results, Is.Empty);
            Assert.That(tried.Try(spot), Is.SameAs(tried), "Looking again is not another miss");
            var solved = tried.Try("door.round-bird");
            Assert.That(solved.Results[0].Outcome, Is.EqualTo(Outcome.Retried));
            Assert.That(solved.Results[0].Misses, Is.EqualTo(1));
        }

        [Test]
        public void LookingAtOtherThingsIsExploringAndNeverAMistake()
        {
            var following = start.FindNote().Follow();
            foreach (var place in new[] { "stone.frog-river", "leaves.stump", "nowhere", null })
                Assert.That(following.Try(place), Is.SameAs(following));
            Assert.That(following.Try("door.round-bird").Results[0].Outcome, Is.EqualTo(Outcome.Independent));
        }

        [Test]
        public void HelpIsRememberedAndNeverCostsTheTreasure()
        {
            var trail = start.FindNote().Follow();
            trail = Resume(trail.Hint().Hear());
            Assert.That(trail.Hint().Hear(), Is.SameAs(trail));
            trail = trail.Try("door.round-bird");
            Assert.That(trail.Clue.Hinted || trail.Clue.Heard, Is.False, "Each clue starts fresh");
            trail = Resume(trail.Try("stone.frog-river").Hint().ShowMe());
            trail = trail.Try("stone.turtle-river").Try("leaves.mushrooms");
            Assert.That(trail.Results.Select(result => result.Outcome),
                Is.EqualTo(new[] { Outcome.Hinted, Outcome.Guided, Outcome.Independent }));
            Assert.That(trail.Results.Select(result => result.Heard), Is.EqualTo(new[] { true, false, false }));
            Assert.That(trail.OwnedRewardId, Is.EqualTo(TreasureSession.PatchId));
        }

        [Test]
        public void EachTrailEndsAtAStoppingPlaceAndThePatchComesOnce()
        {
            var session = start.FindNote();
            for (var trail = 1; trail <= 3; trail++)
            {
                session = Resume(Solve(session, 2));
                Assert.That(session.TrailsFound, Is.EqualTo(trail - 1));
                Assert.That((session.Clue != null, session.Step), Is.EqualTo((true, 3)));
                session = Resume(Solve(session, 1));
                Assert.That((session.Clue, session.TrailsFound), Is.EqualTo(((ClueSession)null, trail)));
                Assert.That(session.OwnedRewardId, Is.EqualTo(TreasureSession.PatchId));
            }
            Assert.That(session.Finished);
            Assert.That(session.Follow(), Is.SameAs(session));
            Assert.That((session.Next, session.Trail, session.Step), Is.EqualTo(((Clue)null, (ClueTrail)null, 0)));
        }

        [Test]
        public void AnImpossibleRecordIsRefused()
        {
            void Refuse(TreasureSession from, Func<TreasureRecord, TreasureRecord> change, string why) =>
                Assert.That(TreasureSession.TryResume(Read(), change(from.Record), out _), Is.False, why);

            var one = start.FindNote().Follow().Try("door.round-bird");
            var done = Solve(start.FindNote(), 3);
            Refuse(start, r => { r.OwnedRewardId = TreasureSession.PatchId; return r; }, "A patch without a treasure");
            Refuse(done, r => { r.OwnedRewardId = null; return r; }, "A treasure without its patch");
            Refuse(one, r => { r.FoundNote = false; return r; }, "Clues without the note");
            Refuse(one, r => { r.Following = null; return r; }, "Lost halfway along a trail");
            Refuse(one, r => { r.Results = null; return r; }, "A clue out of order");
            Refuse(one, r => { r.Results[0].Outcome = Outcome.Pending; return r; }, "An unfinished result");
            Refuse(one, r => { r.Results[0].Misses = 1; return r; }, "A miss without a retry");
            Refuse(one, r => { r.Results[0].ClueId = "river-turtle"; return r; }, "Another clue's result");
            Refuse(one, r => { r.Revision = 2; return r; }, "Another revision");
            Refuse(one, r => { r.Following = new ClueRecord { ClueId = "river-turtle", Tried = new[] { "door.round-bird" } }; return r; }, "A place from another choice");
            Refuse(one, r => { r.Following = new ClueRecord { ClueId = "river-turtle", Tried = new[] { "stone.turtle-river" } }; return r; }, "The answer among the misses");
            Assert.That(TreasureSession.TryResume(null, start.Record, out _), Is.False);
        }

        [TestCase(null)]
        [TestCase("{")]
        [TestCase("{}")]
        public void MissingOrMalformedCluesAreRefused(string json) =>
            Assert.Throws<FormatException>(() => FollowCluesDefinition.Parse(json));

        [TestCase("\"keys\": { \"door\": \"square\" }", "\"keys\": { \"above\": \"doors\" }", Description = "The clue fits two places")]
        [TestCase("\"keys\": { \"door\": \"square\" }", "\"keys\": { \"door\": \"oval\" }", Description = "A key word that is not in the clue")]
        [TestCase("\"keys\": { \"door\": \"square\" }", "\"keys\": { \"roof\": \"square\" }", Description = "An unknown detail")]
        [TestCase("\"spot\": \"door.square-bird\"", "\"spot\": \"door.round-bird\"", Description = "The same answer twice")]
        [TestCase("\"spot\": \"door.square-bird\"", "\"spot\": \"door.oval\"", Description = "A place that does not exist")]
        [TestCase("\"level\": 2", "\"level\": 1", Description = "Levels out of order")]
        [TestCase("\"treasure\": \"shell\"", "\"treasure\": \"bell\"", Description = "One treasure twice")]
        [TestCase("\"language\": \"en\",", "", Description = "A missing field")]
        [TestCase("\"schemaVersion\": 1", "\"schemaVersion\": 2", Description = "A newer format")]
        public void UnfairOrInvalidCluesAreRefused(string original, string altered)
        {
            var changed = Json.Replace(original, altered);
            Assert.That(changed, Is.Not.EqualTo(Json));
            Assert.Throws<FormatException>(() => FollowCluesDefinition.Parse(changed));
        }
    }
}
