using Zuppi.Rules.Adventure;
using Zuppi.Rules.Learning;

namespace Zuppi.Rules
{
    public enum BridgeView { Forest, Offer, Board }

    public struct BridgeRecord
    {
        public string MissionId;
        public bool Accepted;
        public bool FoundStack;
        public bool Completed;
        public string OwnedRewardId;
        public bool BoardOpen;
        public EqualGroupsRecord? Activity;
    }

    // Each valid action produces a new candidate state. The caller keeps the previous
    // state until the candidate (including a potential patch) can be saved.
    public sealed class BridgeSession
    {
        public const string ActivityId = "math.equal-groups.total";
        public const int Revision = 1;

        public BridgeMission Mission { get; }
        public BridgeView View { get; }
        public EqualGroupsSession Activity { get; }
        public BridgeObjective Objective => Mission.Objective(Activity?.Resolved == true);
        public bool CanBuild => View == BridgeView.Board && Objective == BridgeObjective.Build;

        public BridgeRecord Record => new BridgeRecord
        {
            MissionId = BridgeMission.Id,
            Accepted = Mission.Accepted,
            FoundStack = Mission.FoundStack,
            Completed = Mission.Completed,
            OwnedRewardId = Mission.OwnedRewardId,
            BoardOpen = View == BridgeView.Board,
            Activity = Activity?.Record
        };

        public BridgeSession() { }

        BridgeSession(BridgeMission mission, BridgeView view, EqualGroupsSession activity = null)
        {
            Mission = mission;
            View = view;
            Activity = activity;
        }

        public BridgeSession Talk() => View == BridgeView.Forest && !Mission.Accepted
            ? new BridgeSession(Mission, BridgeView.Offer) : this;

        public BridgeSession Later() => View == BridgeView.Offer
            ? new BridgeSession(Mission, BridgeView.Forest) : this;

        public BridgeSession Accept() => View == BridgeView.Offer
            ? new BridgeSession(Mission.Accept(), BridgeView.Forest) : this;

        public BridgeSession Uncover() => View == BridgeView.Forest && !Mission.FoundStack
            ? new BridgeSession(Mission.Uncover(), BridgeView.Forest) : this;

        public static bool Supports(EqualGroupsDefinition definition) =>
            definition != null && definition.ActivityId == ActivityId && definition.Revision == Revision &&
            definition.Plans.Count == 2 && definition.Plans[0].Level == 1 && definition.Plans[1].Level == 2;

        public BridgeSession OpenBoard(EqualGroupsDefinition definition)
        {
            if (View != BridgeView.Forest || !Mission.CanPlan || !Supports(definition)) return this;
            return new BridgeSession(Mission, BridgeView.Board, Activity ?? new EqualGroupsSession(definition));
        }

        public BridgeSession LeaveBoard() => View == BridgeView.Board
            ? new BridgeSession(Mission, BridgeView.Forest, Activity) : this;

        EqualGroupsSession ActiveBoard => View == BridgeView.Board ? Activity : null;

        public BridgeSession ChoosePlan(string id) => WithActivity(ActiveBoard?.ChoosePlan(id));
        public BridgeSession Select(int choice) => WithActivity(ActiveBoard?.Select(choice));
        public BridgeSession Check() => WithActivity(ActiveBoard?.Check());
        public BridgeSession Hint() => WithActivity(ActiveBoard?.Hint());
        public BridgeSession ShowMe() => WithActivity(ActiveBoard?.ShowMe());

        BridgeSession WithActivity(EqualGroupsSession next) =>
            next == null || next == Activity ? this : new BridgeSession(Mission, View, next);

        public BridgeSession Build()
        {
            if (!CanBuild) return this;
            return new BridgeSession(Mission.Build(Activity.Resolved), BridgeView.Forest, Activity);
        }

        // Says whether this version has the content a saved mission was made with.
        public static bool Supports(BridgeRecord record) => record.MissionId == BridgeMission.Id &&
            (!record.Activity.HasValue || record.Activity.Value.ActivityId == ActivityId &&
            record.Activity.Value.Revision == Revision);

        public static bool TryResume(EqualGroupsDefinition definition, BridgeRecord record, out BridgeSession session)
        {
            session = null;
            if (record.MissionId != BridgeMission.Id) return false;
            var mission = new BridgeMission();
            if (record.Accepted) mission = mission.Accept();
            if (record.FoundStack) mission = mission.Uncover();

            EqualGroupsSession activity = null;
            if (record.Activity.HasValue && (!mission.CanPlan || !Supports(definition) ||
                !EqualGroupsSession.TryResume(definition, record.Activity.Value, out activity))) return false;
            if (record.BoardOpen && (activity == null || record.Completed)) return false;

            // Reuse the build preconditions before accepting any saved reward.
            if (record.Completed) mission = mission.Build(activity?.Resolved == true);
            if (mission.Completed != record.Completed || mission.OwnedRewardId != record.OwnedRewardId) return false;

            var view = record.BoardOpen ? BridgeView.Board : BridgeView.Forest;
            session = new BridgeSession(mission, view, activity);
            return true;
        }
    }
}
