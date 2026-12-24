using System;

namespace Zuppi.Rules.Learning
{
    public enum Outcome { Pending, Independent, Retried, Hinted, Guided }
    public enum Cue { None, SingleGroup, Sum, OutlineOneGroup, RepeatedAddition }

    // A copy of the evidence at one point in time. No input history or timing data.
    public struct EqualGroupsRecord
    {
        public string ActivityId;
        public int Revision;
        public string PlanId;
        public int? Selection;
        public int HintStep;
        public int Submissions;
        public int SingleGroupErrors;
        public int SumErrors;
        public Cue Feedback;
        public Outcome Outcome;
    }

    public sealed class EqualGroupsSession
    {
        const int LastHint = 2;

        public EqualGroupsDefinition Definition { get; }
        public EqualGroupsPlan Plan { get; }
        public EqualGroupsRecord Record { get; }
        public bool Resolved => Record.Outcome != Outcome.Pending;
        public bool CanChangePlan => !Resolved && Record.HintStep == 0 && Record.Submissions == 0;
        public bool CanCheck => !Resolved && Record.Selection.HasValue;

        public EqualGroupsSession(EqualGroupsDefinition definition)
        {
            Definition = definition ?? throw new ArgumentNullException(nameof(definition));
            Record = new EqualGroupsRecord { ActivityId = definition.ActivityId, Revision = definition.Revision };
        }

        EqualGroupsSession(EqualGroupsDefinition definition, EqualGroupsPlan plan, EqualGroupsRecord record)
        {
            Definition = definition;
            Plan = plan;
            Record = record;
        }

        public EqualGroupsSession ChoosePlan(string id)
        {
            if (!CanChangePlan) return this;
            var plan = Definition.FindPlan(id);
            if (plan == null || plan == Plan) return this;
            var next = Record;
            next.PlanId = id;
            next.Selection = null;
            return new EqualGroupsSession(Definition, plan, next);
        }

        public EqualGroupsSession Select(int choice)
        {
            if (Resolved || Plan == null || !Plan.Offers(choice) || Record.Selection == choice) return this;
            var next = Record;
            next.Selection = choice;
            return new EqualGroupsSession(Definition, Plan, next);
        }

        public EqualGroupsSession Check()
        {
            if (!CanCheck) return this;
            var next = Record;
            next.Selection = null;
            next.Submissions = checked(next.Submissions + 1);
            if (Record.Selection == Plan.Total)
            {
                next.Outcome = CorrectOutcome(next);
                next.Feedback = Cue.None;
            }
            else if (Record.Selection == Plan.PerGroup)
            {
                next.SingleGroupErrors++;
                next.Feedback = Cue.SingleGroup;
            }
            else
            {
                next.SumErrors++;
                next.Feedback = Cue.Sum;
            }
            return new EqualGroupsSession(Definition, Plan, next);
        }

        static Outcome CorrectOutcome(EqualGroupsRecord record) =>
            record.HintStep > 0 ? Outcome.Hinted : record.Submissions > 1 ? Outcome.Retried : Outcome.Independent;

        public EqualGroupsSession Hint()
        {
            if (Resolved || Plan == null || Record.Feedback == Cue.RepeatedAddition) return this;
            var next = Record;
            next.HintStep = Math.Min(LastHint, next.HintStep + 1);
            next.Feedback = next.HintStep == 1 ? Cue.OutlineOneGroup : Cue.RepeatedAddition;
            return new EqualGroupsSession(Definition, Plan, next);
        }

        public EqualGroupsSession ShowMe()
        {
            if (Resolved || Plan == null) return this;
            var next = Record;
            next.Outcome = Outcome.Guided;
            next.Feedback = Cue.None;
            next.Selection = null;
            return new EqualGroupsSession(Definition, Plan, next);
        }

        public static bool TryResume(EqualGroupsDefinition definition, EqualGroupsRecord record,
            out EqualGroupsSession session)
        {
            session = null;
            if (definition == null || record.ActivityId != definition.ActivityId || record.Revision != definition.Revision)
                return false;
            var plan = definition.FindPlan(record.PlanId);
            if (plan == null && (record.PlanId != null || record.HintStep != 0 ||
                record.Submissions != 0 || record.Outcome != Outcome.Pending)) return false;
            if (record.Selection.HasValue && (plan == null || !plan.Offers(record.Selection.Value))) return false;
            if (!ValidEvidence(record)) return false;

            session = new EqualGroupsSession(definition, plan, record);
            return true;
        }

        static bool ValidEvidence(EqualGroupsRecord record)
        {
            if (record.HintStep < 0 || record.HintStep > LastHint || record.Submissions < 0 ||
                record.SingleGroupErrors < 0 || record.SumErrors < 0) return false;

            // Only a checked correct answer contributes a submission beyond the two error counts.
            long errors = (long)record.SingleGroupErrors + record.SumErrors;
            if (record.Outcome != Outcome.Pending)
            {
                if (record.Selection.HasValue || record.Feedback != Cue.None) return false;
                if (record.Outcome == Outcome.Guided) return errors == record.Submissions;
                return errors + 1 == record.Submissions && record.Outcome == CorrectOutcome(record);
            }

            if (errors != record.Submissions || record.Submissions == int.MaxValue) return false;
            return record.Feedback switch
            {
                Cue.None => record.HintStep == 0 && errors == 0,
                Cue.SingleGroup => record.SingleGroupErrors > 0,
                Cue.Sum => record.SumErrors > 0,
                Cue.OutlineOneGroup => record.HintStep == 1,
                Cue.RepeatedAddition => record.HintStep == LastHint,
                _ => false
            };
        }
    }
}
