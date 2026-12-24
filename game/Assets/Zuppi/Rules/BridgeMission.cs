namespace Zuppi.Rules.Adventure
{
    public enum BridgeObjective { None, FindStack, Plan, Build }

    // The adventure only needs to know whether the activity was resolved.
    public readonly struct BridgeMission
    {
        public const string Id = "forest.repair-the-bridge";
        public const string PatchId = "patch.bridge";

        public bool Accepted { get; }
        public bool FoundStack { get; }
        public bool Completed { get; }
        public string OwnedRewardId => Completed ? PatchId : null;
        public bool CanPlan => Accepted && FoundStack && !Completed;

        BridgeMission(bool accepted, bool foundStack, bool completed)
        {
            Accepted = accepted;
            FoundStack = foundStack;
            Completed = completed;
        }

        public BridgeObjective Objective(bool resolved)
        {
            if (!Accepted || Completed) return BridgeObjective.None;
            if (!FoundStack) return BridgeObjective.FindStack;
            return resolved ? BridgeObjective.Build : BridgeObjective.Plan;
        }

        internal BridgeMission Accept() => new BridgeMission(true, FoundStack, Completed);
        internal BridgeMission Uncover() => new BridgeMission(Accepted, true, Completed);
        internal BridgeMission Build(bool resolved) =>
            CanPlan && resolved ? new BridgeMission(true, true, true) : this;
    }
}
