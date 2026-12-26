using System;
using System.Linq;

namespace Zuppi.Rules.Learning
{
    // How one clue ended. Hearing it is kept apart, because reading and listening are different skills.
    public struct ClueResult
    {
        public string ClueId;
        public Outcome Outcome;
        // Different wrong places tried, never the number of taps.
        public int Misses;
        public bool Heard;
    }

    // The clue a child is following. A copy of the evidence, with no input history or timing data.
    public struct ClueRecord : IEquatable<ClueRecord>
    {
        public string ClueId;
        public string[] Tried;
        public bool Hinted;
        public bool Shown;
        public bool Heard;

        public bool Equals(ClueRecord other) => ClueId == other.ClueId && Hinted == other.Hinted &&
            Shown == other.Shown && Heard == other.Heard && (Tried ?? Array.Empty<string>()).SequenceEqual(other.Tried ?? Array.Empty<string>());

        public override bool Equals(object other) => other is ClueRecord record && Equals(record);
        public override int GetHashCode() => HashCode.Combine(ClueId, Hinted, Shown, Heard, Tried?.Length ?? 0);
    }

    public sealed class ClueSession
    {
        readonly string[] tried;

        public Clue Clue { get; }
        public bool Hinted { get; }
        public bool Shown { get; }
        public bool Heard { get; }
        // The word that did not fit the last place, until something else is asked for.
        public string Missed { get; }

        public ClueRecord Record => new ClueRecord
        {
            ClueId = Clue.Id, Tried = (string[])tried.Clone(), Hinted = Hinted, Shown = Shown, Heard = Heard
        };

        internal ClueSession(Clue clue) : this(clue, Array.Empty<string>(), false, false, false, null) { }

        ClueSession(Clue clue, string[] tried, bool hinted, bool shown, bool heard, string missed)
        {
            Clue = clue;
            this.tried = tried;
            Hinted = hinted;
            Shown = shown;
            Heard = heard;
            Missed = missed;
        }

        // Only the places this clue is choosing between count. Looking at anything else is exploring.
        public bool Chooses(ClueSpot spot) => spot != null && spot.Group == Clue.Spot.Group;
        public bool Leads(ClueSpot spot) => spot == Clue.Spot;

        internal ClueSession Miss(ClueSpot spot)
        {
            if (!Chooses(spot) || Leads(spot)) return this;
            var missed = Clue.Missed(spot);
            if (tried.Contains(spot.Id))
                return missed == Missed ? this : new ClueSession(Clue, tried, Hinted, Shown, Heard, missed);
            return new ClueSession(Clue, tried.Append(spot.Id).ToArray(), Hinted, Shown, Heard, missed);
        }

        internal ClueSession Hint() => Hinted ? this : new ClueSession(Clue, tried, true, Shown, Heard, Missed);
        internal ClueSession ShowMe() => Shown ? this : new ClueSession(Clue, tried, Hinted, true, Heard, Missed);
        internal ClueSession Hear() => Heard ? this : new ClueSession(Clue, tried, Hinted, Shown, true, Missed);

        internal ClueResult Finish() => new ClueResult
        {
            ClueId = Clue.Id, Misses = tried.Length, Heard = Heard,
            Outcome = Shown ? Outcome.Guided : Hinted ? Outcome.Hinted : tried.Length > 0 ? Outcome.Retried : Outcome.Independent
        };

        internal static bool TryResume(FollowCluesDefinition definition, Clue clue, ClueRecord record, out ClueSession session)
        {
            session = null;
            var tried = record.Tried ?? Array.Empty<string>();
            if (record.ClueId != clue.Id || tried.Distinct().Count() != tried.Length) return false;
            var fresh = new ClueSession(clue);
            foreach (var id in tried)
            {
                var spot = definition.FindSpot(id);
                if (!fresh.Chooses(spot) || fresh.Leads(spot)) return false;
            }
            var last = tried.Length > 0 ? clue.Missed(definition.FindSpot(tried[^1])) : null;
            session = new ClueSession(clue, (string[])tried.Clone(), record.Hinted, record.Shown, record.Heard, last);
            return true;
        }

        // Whether a saved result could have come from this clue.
        internal static bool Possible(FollowCluesDefinition definition, Clue clue, ClueResult result)
        {
            var others = definition.Spots.Count(spot => spot.Group == clue.Spot.Group) - 1;
            if (result.ClueId != clue.Id || result.Misses < 0 || result.Misses > others) return false;
            return result.Outcome switch
            {
                Outcome.Independent => result.Misses == 0,
                Outcome.Retried => result.Misses > 0,
                Outcome.Hinted => true,
                Outcome.Guided => true,
                _ => false
            };
        }
    }
}
