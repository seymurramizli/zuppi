using NUnit.Framework;
using Zuppi.Rules.Learning;

namespace Zuppi.Rules.Tests
{
    public class EqualGroupsSessionTests
    {
        EqualGroupsSession start;

        [SetUp]
        public void Begin() => start = new EqualGroupsSession(ActivityFixture.Read());

        static EqualGroupsSession Resume(EqualGroupsSession original)
        {
            var copy = ActivityFixture.RoundTrip(original.Record);
            Assert.That(EqualGroupsSession.TryResume(ActivityFixture.Read(), copy, out var restored), Is.True);
            Assert.That(restored.Record, Is.EqualTo(original.Record));
            return restored;
        }

        [Test]
        public void ChangingAChoiceDoesNotSpendAnAttempt()
        {
            var draft = start.ChoosePlan("two-bundles").Select(5).Select(6);
            Assert.That(draft.Record.Submissions, Is.Zero);
            Assert.That(draft.Record.Feedback, Is.EqualTo(Cue.None));
            Assert.That(draft.CanCheck, Is.True);
            var solved = draft.Check();
            Assert.That(solved.Record.Outcome, Is.EqualTo(Outcome.Independent));
            Assert.That(solved.Record.Submissions, Is.EqualTo(1));
            Assert.That(solved.Record.SingleGroupErrors + solved.Record.SumErrors, Is.Zero);
            Assert.That(solved.Record.Selection, Is.Null);
            Assert.That(draft.Record.Selection, Is.EqualTo(6));
        }

        [Test]
        public void CheckConsumesOneSelectionAndRecordsOnlyTheObservedErrors()
        {
            var first = start.ChoosePlan("two-bundles").Select(3).Check();
            Assert.That(first.Record.Feedback, Is.EqualTo(Cue.SingleGroup));
            Assert.That(first.Record.Selection, Is.Null);
            Assert.That(first.Check(), Is.SameAs(first));
            var second = first.Select(5).Check();
            Assert.That(second.Record.Feedback, Is.EqualTo(Cue.Sum));
            var final = Resume(second).Select(6).Check();
            Assert.That(final.Record.Outcome, Is.EqualTo(Outcome.Retried));
            Assert.That(final.Record.Submissions, Is.EqualTo(3));
            Assert.That(final.Record.SingleGroupErrors, Is.EqualTo(1));
            Assert.That(final.Record.SumErrors, Is.EqualTo(1));
            Resume(final);
        }

        [Test]
        public void HintsKeepTheSelectionAndStopAtRepeatedAddition()
        {
            var one = start.ChoosePlan("three-bundles").Select(12).Hint();
            Assert.That(one.Record.Feedback, Is.EqualTo(Cue.OutlineOneGroup));
            var two = one.Hint();
            Assert.That(two.Record.Feedback, Is.EqualTo(Cue.RepeatedAddition));
            Assert.That(two.Hint(), Is.SameAs(two));
            var final = two.Check();
            Assert.That(final.Record.Outcome, Is.EqualTo(Outcome.Hinted));
            Assert.That(final.Record.HintStep, Is.EqualTo(2));
            Assert.That(final.Record.Submissions, Is.EqualTo(1));
        }

        [Test]
        public void ResumeKeepsThePendingAnswerAndHintAfterASumError()
        {
            var pending = start.ChoosePlan("three-bundles").Select(7).Check().Hint().Select(12);
            var resumed = Resume(pending);
            Assert.That(resumed.Plan.Id, Is.EqualTo("three-bundles"));
            Assert.That(resumed.Record.Selection, Is.EqualTo(12));
            Assert.That(resumed.Record.Feedback, Is.EqualTo(Cue.OutlineOneGroup));
            Assert.That(resumed.Record.Submissions, Is.EqualTo(1));
            var final = resumed.Check();
            Assert.That(final.Record.Outcome, Is.EqualTo(Outcome.Hinted));
            Assert.That(final.Record.HintStep, Is.EqualTo(1));
            Assert.That(final.Record.Submissions, Is.EqualTo(2));
            Assert.That(final.Record.SumErrors, Is.EqualTo(1));
            Assert.That(final.Record.SingleGroupErrors, Is.Zero);
            Resume(final);
        }

        [Test]
        public void WorkedExampleNeverCountsAsASubmission()
        {
            var first = Resume(start.ChoosePlan("two-bundles").Select(6).ShowMe());
            Assert.That(first.Record.Outcome, Is.EqualTo(Outcome.Guided));
            Assert.That(first.Record.Submissions, Is.Zero);
            Assert.That(first.Record.Selection, Is.Null);

            var second = Resume(start.ChoosePlan("three-bundles").Select(4).Check().Hint().ShowMe());
            Assert.That(second.Record.Outcome, Is.EqualTo(Outcome.Guided));
            Assert.That(second.Record.SingleGroupErrors, Is.EqualTo(1));
            Assert.That(second.Record.HintStep, Is.EqualTo(1));
            Assert.That(second.Record.Submissions, Is.EqualTo(1));
        }

        [Test]
        public void PlanChangeClearsOnlyUncommittedWork()
        {
            var draft = Resume(start.ChoosePlan("two-bundles").Select(6));
            Assert.That(draft.Record.Outcome, Is.EqualTo(Outcome.Pending));
            Assert.That(draft.Record.Submissions, Is.Zero);
            Assert.That(draft.ChoosePlan("two-bundles"), Is.SameAs(draft));
            Assert.That(draft.ChoosePlan("missing"), Is.SameAs(draft));
            var changed = draft.ChoosePlan("three-bundles");
            Assert.That(changed.Record.Selection, Is.Null);
            Assert.That(changed.CanCheck, Is.False);
            foreach (var locked in new[] { changed.Hint(), changed.Select(7).Check(), changed.ShowMe() })
                Assert.That(locked.ChoosePlan("two-bundles"), Is.SameAs(locked));
        }

        [Test]
        public void UnknownChoicesAndReplayedActionsCannotCreateOrReplaceAResult()
        {
            var blank = Resume(start);
            Assert.That(blank.ChoosePlan("missing").Select(6).Check().Hint().ShowMe(), Is.SameAs(blank));
            var plan = blank.ChoosePlan("three-bundles");
            Assert.That(plan.Select(6).Check(), Is.SameAs(plan));
            var solved = plan.Select(12).Check();
            Assert.That(solved.Check().Hint().ShowMe().Select(4).Check().ChoosePlan("two-bundles"), Is.SameAs(solved));
            Assert.That(solved.Record.Submissions, Is.EqualTo(1));
            Assert.That(solved.Record.Outcome, Is.EqualTo(Outcome.Independent));
        }

        [Test]
        public void ResumeRejectsUnknownBindingsAndImpossibleEvidence()
        {
            var current = start.ChoosePlan("two-bundles").Select(3).Check();
            void Reject(EqualGroupsRecord record)
            {
                Assert.That(EqualGroupsSession.TryResume(start.Definition, record, out var rejected), Is.False);
                Assert.That(rejected, Is.Null);
            }

            var bad = current.Record;
            bad.ActivityId = "other";
            Reject(bad);
            bad = current.Record;
            bad.Revision++;
            Reject(bad);
            bad = current.Record;
            bad.PlanId = "missing";
            Reject(bad);
            bad = current.Record;
            bad.Selection = 12;
            Reject(bad);
            bad = current.Record;
            bad.HintStep = 3;
            Reject(bad);
            bad = current.Record;
            bad.Submissions++;
            Reject(bad);
            bad = current.Record;
            bad.Feedback = Cue.Sum;
            Reject(bad);
            bad = current.ShowMe().Record;
            bad.Outcome = Outcome.Independent;
            Reject(bad);
            bad = current.Select(6).Check().Record;
            bad.Outcome = Outcome.Hinted;
            Reject(bad);
            Resume(current);
        }
    }
}
