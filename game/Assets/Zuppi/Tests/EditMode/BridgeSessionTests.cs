using NUnit.Framework;
using Zuppi.Rules.Adventure;
using Zuppi.Rules.Learning;

namespace Zuppi.Rules.Tests
{
    public class BridgeSessionTests
    {
        EqualGroupsDefinition definition;
        BridgeSession start;

        [SetUp]
        public void Begin()
        {
            definition = ActivityFixture.Read();
            start = new BridgeSession();
        }

        static BridgeSession Resume(BridgeSession original)
        {
            var copy = ActivityFixture.RoundTrip(original.Record);
            Assert.That(BridgeSession.TryResume(ActivityFixture.Read(), copy, out var restored), Is.True);
            Assert.That(restored.Record, Is.EqualTo(original.Record));
            return restored;
        }

        [Test]
        public void AcceptFirstRequiresTheStack()
        {
            Assert.That(start.Accept(), Is.SameAs(start));
            Assert.That(start.Objective, Is.EqualTo(BridgeObjective.None));
            var accepted = start.Talk().Accept();
            Assert.That(accepted.Mission.Accepted, Is.True);
            Assert.That(accepted.Objective, Is.EqualTo(BridgeObjective.FindStack));
            Assert.That(accepted.OpenBoard(definition).Talk().Accept().Later(), Is.SameAs(accepted));
            var ready = accepted.Uncover();
            Assert.That(ready.Objective, Is.EqualTo(BridgeObjective.Plan));
            Assert.That(ready.Uncover(), Is.SameAs(ready));
            Assert.That(ready.OpenBoard(definition).View, Is.EqualTo(BridgeView.Board));
        }

        [Test]
        public void FindingTheStackBeforeLaterPreservesTheDiscoveryWithoutStartingALesson()
        {
            var found = start.Uncover();
            Assert.That(found.Mission.FoundStack, Is.True);
            Assert.That(found.OpenBoard(definition), Is.SameAs(found));
            var offer = found.Talk();
            Assert.That(offer.View, Is.EqualTo(BridgeView.Offer));
            var later = offer.Later();
            Assert.That(later.View, Is.EqualTo(BridgeView.Forest));
            Assert.That(later.Mission.Accepted, Is.False);
            Assert.That(later.Mission.FoundStack, Is.True);
            Assert.That(later.Objective, Is.EqualTo(BridgeObjective.None));
            Assert.That(later.Activity, Is.Null);
            Assert.That(later.Accept().Uncover().OpenBoard(definition), Is.SameAs(later));
            var accepted = Resume(later).Talk().Accept();
            Assert.That(accepted.Objective, Is.EqualTo(BridgeObjective.Plan));
            Assert.That(accepted.OpenBoard(definition).View, Is.EqualTo(BridgeView.Board));
        }

        [Test]
        public void NoEarlyBuildOrAutomaticAnswer()
        {
            var accepted = start.Talk().Accept();
            var found = accepted.Uncover();
            var board = found.OpenBoard(definition);
            var plan = board.ChoosePlan("three-bundles");
            foreach (var state in new[] { start, start.Talk(), start.Uncover(), accepted, found, board,
                plan, plan.Hint(), plan.Select(12), plan.Select(7).Check(), plan.Select(6).Check() })
            {
                Assert.That(state.CanBuild, Is.False);
                Assert.That(state.Build(), Is.SameAs(state));
                Assert.That(state.Mission.OwnedRewardId, Is.Null);
            }
            Assert.That(board.ShowMe(), Is.SameAs(board));
            Assert.That(board.OpenBoard(definition), Is.SameAs(board));
        }

        [Test]
        public void LeavingTheBoardBlocksStaleInputAndReopeningKeepsTheChoice()
        {
            var board = start.Uncover().Talk().Accept().OpenBoard(definition).ChoosePlan("three-bundles");
            var pending = board.Select(7).Check().Hint().Select(12).LeaveBoard();
            Assert.That(pending.View, Is.EqualTo(BridgeView.Forest));
            Assert.That(pending.ChoosePlan("two-bundles").Select(4).Hint().Check().ShowMe().Build(), Is.SameAs(pending));
            var resumed = Resume(pending).OpenBoard(definition);
            Assert.That(resumed.Activity.Record.Selection, Is.EqualTo(12));
            var solved = resumed.Check().LeaveBoard();
            Assert.That(solved.Objective, Is.EqualTo(BridgeObjective.Build));
            Assert.That(solved.Build(), Is.SameAs(solved));
            var returned = Resume(solved).OpenBoard(definition);
            Assert.That(returned.CanBuild, Is.True);
            Assert.That(returned.Activity.Record.Outcome, Is.EqualTo(Outcome.Hinted));
            Assert.That(returned.Activity.Record.Submissions, Is.EqualTo(2));
            Assert.That(returned.Activity.Record.SumErrors, Is.EqualTo(1));
        }

        [Test]
        public void GuidedResultReturnsDirectlyToBuildAndCompletedBridgeKeepsThePatch()
        {
            var board = start.Talk().Accept().Uncover().OpenBoard(definition);
            var guided = Resume(board.ChoosePlan("two-bundles").ShowMe());
            Assert.That(guided.CanBuild, Is.True);
            Assert.That(guided.Activity.Record.Outcome, Is.EqualTo(Outcome.Guided));
            Assert.That(guided.Activity.Record.Submissions, Is.Zero);
            var completed = Resume(guided.Build());
            Assert.That(completed.Mission.Completed, Is.True);
            Assert.That(completed.Mission.OwnedRewardId, Is.EqualTo(BridgeMission.PatchId));
            Assert.That(completed.Build().OpenBoard(definition).Build(), Is.SameAs(completed));
        }

        [Test]
        public void OpenBoardRestoresThePendingChoiceWithoutSubmitting()
        {
            var board = start.Uncover().Talk().Later().Talk().Accept().OpenBoard(definition);
            var draft = board.ChoosePlan("three-bundles").Select(7).Check().Hint().Select(12);
            var restored = Resume(draft);
            Assert.That(restored.View, Is.EqualTo(BridgeView.Board));
            Assert.That(restored.Activity.Record.Submissions, Is.EqualTo(1));
            Assert.That(restored.Activity.Record.Feedback, Is.EqualTo(Cue.OutlineOneGroup));
            var built = Resume(restored.Check().Build());
            Assert.That(built.Activity.Record.Outcome, Is.EqualTo(Outcome.Hinted));
            Assert.That(built.Activity.Record.Submissions, Is.EqualTo(2));
            Assert.That(built.Activity.Record.SumErrors, Is.EqualTo(1));
            Assert.That(built.Activity.Plan.Total, Is.EqualTo(12));
            Assert.That(built.Mission.OwnedRewardId, Is.EqualTo(BridgeMission.PatchId));
        }

        [Test]
        public void InconsistentRecordsCannotOpenTheCrossingOrCreateAReward()
        {
            void Reject(BridgeRecord record)
            {
                Assert.That(BridgeSession.TryResume(definition, record, out var rejected), Is.False);
                Assert.That(rejected, Is.Null);
            }

            var pending = start.Talk().Accept().Uncover().OpenBoard(definition).ChoosePlan("two-bundles");
            var built = pending.ShowMe().Build();
            var bad = built.Record;
            bad.MissionId = "unknown";
            Reject(bad);
            bad = built.Record;
            bad.FoundStack = false;
            Reject(bad);
            bad = built.Record;
            bad.OwnedRewardId = null;
            Reject(bad);
            bad = built.Record;
            bad.BoardOpen = true;
            Reject(bad);
            bad = built.Record;
            bad.Activity = pending.Activity.Record;
            Reject(bad);
            bad = pending.Record;
            bad.Activity = null;
            Reject(bad);
            bad = pending.Record;
            bad.OwnedRewardId = BridgeMission.PatchId;
            Reject(bad);
            Assert.That(BridgeSession.TryResume(null, pending.Record, out _), Is.False);
            Resume(pending);
        }

        [TestCase("two-bundles", 6, 3)]
        [TestCase("three-bundles", 12, 7)]
        public void EveryResolutionGrantsTheSameSinglePatchAndKeepsTheChosenPlan(string id, int correct, int wrong)
        {
            var plan = start.Talk().Accept().Uncover().OpenBoard(definition).ChoosePlan(id);
            foreach (var ready in new[] { plan.Select(correct).Check(), plan.Select(wrong).Check().Select(correct).Check(),
                plan.Hint().Select(correct).Check(), plan.ShowMe(), plan.Select(wrong).Check().ShowMe() })
            {
                Assert.That(ready.CanBuild, Is.True);
                var built = ready.Build();
                Assert.That(ready.Mission.OwnedRewardId, Is.Null);
                Assert.That(ready.Mission.Completed, Is.False);
                Assert.That(built.Mission.Completed, Is.True);
                Assert.That(built.Mission.OwnedRewardId, Is.EqualTo(BridgeMission.PatchId));
                Assert.That(built.Mission.FoundStack, Is.True);
                Assert.That(built.View, Is.EqualTo(BridgeView.Forest));
                Assert.That(built.Objective, Is.EqualTo(BridgeObjective.None));
                Assert.That(built.Activity, Is.SameAs(ready.Activity));
                Assert.That(built.Activity.Plan.Id, Is.EqualTo(id));
                Assert.That(built.Build().Uncover().Talk().Accept().OpenBoard(definition).ShowMe().Build(),
                    Is.SameAs(built));
            }
        }

        [TestCase("math.equal-groups.total", "math.other")]
        [TestCase("\"revision\":1", "\"revision\":2")]
        [TestCase("\"level\":2", "\"level\":3")]
        public void MissingOrIncompatibleContentLeavesPendingStateIntact(string original, string replacement)
        {
            var ready = start.Uncover().Talk().Accept();
            var pending = ready.OpenBoard(definition).ChoosePlan("two-bundles").Select(5).LeaveBoard();
            var other = EqualGroupsDefinition.Parse(ActivityFixture.CompactJson().Replace(original, replacement));
            foreach (var state in new[] { ready, pending })
            {
                Assert.That(state.OpenBoard(null), Is.SameAs(state));
                Assert.That(state.OpenBoard(other), Is.SameAs(state));
            }
            Assert.That(pending.OpenBoard(definition).Activity.Record.Selection, Is.EqualTo(5));
        }
    }
}
