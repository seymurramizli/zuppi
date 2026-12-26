using System;
using System.Collections.Generic;
using System.Linq;
using Zuppi.Rules.Learning;

namespace Zuppi.Rules
{
    public struct TreasureRecord : IEquatable<TreasureRecord>
    {
        public string MissionId;
        public string ActivityId;
        public int Revision;
        public bool FoundNote;
        // The clue being followed. Null while the child is only exploring.
        public ClueRecord? Following;
        public ClueResult[] Results;
        public string OwnedRewardId;

        public bool Equals(TreasureRecord other) => MissionId == other.MissionId && ActivityId == other.ActivityId &&
            Revision == other.Revision && FoundNote == other.FoundNote && OwnedRewardId == other.OwnedRewardId &&
            Nullable.Equals(Following, other.Following) &&
            (Results ?? Array.Empty<ClueResult>()).SequenceEqual(other.Results ?? Array.Empty<ClueResult>());

        public override bool Equals(object other) => other is TreasureRecord record && Equals(record);
        public override int GetHashCode() => HashCode.Combine(MissionId, FoundNote, Results?.Length ?? 0, OwnedRewardId);
    }

    // Hunts through the far wood. Each valid action gives a new state, kept only once it has been saved.
    // The adventure needs to know that a clue was solved, never how.
    public sealed class TreasureSession
    {
        public const string MissionId = "forest.treasure-trail";
        public const string ActivityId = "reading.follow-clues";
        public const int Revision = 1;
        public const string PatchId = "patch.trail";

        readonly ClueResult[] results;

        public FollowCluesDefinition Definition { get; }
        public bool FoundNote { get; }
        public ClueSession Clue { get; }
        public IReadOnlyList<ClueResult> Results => results;

        // The next clue, whether or not the child is following it.
        public Clue Next => results.Length < Definition.Clues.Count ? Definition.Clues[results.Length] : null;
        public bool Finished => Next == null;
        public int TrailsFound => Definition.Trails.Count(Done);
        // One patch for the first treasure. Later trails bring their own treasures.
        public string OwnedRewardId => TrailsFound > 0 ? PatchId : null;
        public ClueTrail Trail => Definition.Trails.FirstOrDefault(trail => !Done(trail));
        // Counts from 1 within the present trail.
        public int Step => Trail == null ? 0 : Trail.Clues.TakeWhile(clue => clue != Next).Count() + 1;
        public bool TrailStarted => Step > 1 || Clue != null;

        public TreasureRecord Record => new TreasureRecord
        {
            MissionId = MissionId, ActivityId = ActivityId, Revision = Revision, FoundNote = FoundNote,
            Following = Clue?.Record, Results = (ClueResult[])results.Clone(), OwnedRewardId = OwnedRewardId
        };

        public static TreasureRecord NewRecord => new TreasureRecord
        {
            MissionId = MissionId, ActivityId = ActivityId, Revision = Revision, Results = Array.Empty<ClueResult>()
        };

        public TreasureSession(FollowCluesDefinition definition)
            : this(Supports(definition) ? definition : throw new ArgumentException("Unsupported clues.", nameof(definition)),
                false, null, Array.Empty<ClueResult>()) { }

        TreasureSession(FollowCluesDefinition definition, bool foundNote, ClueSession clue, ClueResult[] results)
        {
            Definition = definition;
            FoundNote = foundNote;
            Clue = clue;
            this.results = results;
        }

        public bool Done(ClueTrail trail) => Solved(trail.Clues[trail.Clues.Count - 1]);
        public bool Solved(Clue clue) => results.Any(result => result.ClueId == clue.Id);

        public TreasureSession FindNote() => FoundNote ? this : new TreasureSession(Definition, true, null, results);

        public TreasureSession Follow() => !FoundNote || Clue != null || Finished ? this
            : new TreasureSession(Definition, true, new ClueSession(Next), results);

        public TreasureSession Hint() => With(Clue?.Hint());
        public TreasureSession ShowMe() => With(Clue?.ShowMe());
        public TreasureSession Hear() => With(Clue?.Hear());

        // Looks somewhere. A child who is only exploring changes nothing.
        public TreasureSession Try(string spotId)
        {
            var spot = Definition.FindSpot(spotId);
            if (Clue == null || spot == null) return this;
            if (!Clue.Leads(spot)) return With(Clue.Miss(spot));
            var found = results.Append(Clue.Finish()).ToArray();
            var next = new TreasureSession(Definition, true, null, found);
            // The next clue is waiting right there. The end of a trail is a place to stop.
            return next.Step > 1 ? next.Follow() : next;
        }

        TreasureSession With(ClueSession next) =>
            next == null || next == Clue ? this : new TreasureSession(Definition, FoundNote, next, results);

        public static bool Supports(FollowCluesDefinition definition) =>
            definition != null && definition.ActivityId == ActivityId && definition.Revision == Revision;

        public static bool Supports(TreasureRecord record) =>
            record.MissionId == MissionId && record.ActivityId == ActivityId && record.Revision == Revision;

        public static bool TryResume(FollowCluesDefinition definition, TreasureRecord record, out TreasureSession session)
        {
            session = null;
            var results = record.Results ?? Array.Empty<ClueResult>();
            if (!Supports(record) || !Supports(definition) || results.Length > definition.Clues.Count) return false;
            for (var i = 0; i < results.Length; i++)
                if (!ClueSession.Possible(definition, definition.Clues[i], results[i])) return false;
            if (!record.FoundNote && (results.Length > 0 || record.Following.HasValue)) return false;

            var resumed = new TreasureSession(definition, record.FoundNote, null, (ClueResult[])results.Clone());
            if (record.Following is { } following)
            {
                if (resumed.Finished || !ClueSession.TryResume(definition, resumed.Next, following, out var clue)) return false;
                resumed = new TreasureSession(definition, true, clue, resumed.results);
            }
            // Within a trail there is always a clue in hand.
            else if (resumed.Step > 1) return false;
            if (resumed.OwnedRewardId != record.OwnedRewardId) return false;
            session = resumed;
            return true;
        }
    }
}
