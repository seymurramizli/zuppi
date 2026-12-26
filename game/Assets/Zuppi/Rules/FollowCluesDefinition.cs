using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.RegularExpressions;
using static Zuppi.Rules.Learning.ContentFields;

namespace Zuppi.Rules.Learning
{
    // A place a clue can describe. Spots in one group look alike and differ in their details.
    public sealed class ClueSpot
    {
        public string Id { get; }
        public string Group { get; }
        // What a child reads when they look here without following a clue to this group.
        public string Look { get; }
        internal IReadOnlyDictionary<string, string> Details { get; }

        internal ClueSpot(string id, string group, string look, Dictionary<string, string> details)
        {
            Id = id;
            Group = group;
            Look = look;
            Details = details;
        }
    }

    public sealed class Clue
    {
        readonly List<(string detail, string word)> keys;

        public string Id { get; }
        public ClueSpot Spot { get; }
        public string Text { get; }

        internal Clue(string id, ClueSpot spot, string text, List<(string, string)> keys)
        {
            Id = id;
            Spot = spot;
            Text = text;
            this.keys = keys;
        }

        // The words that tell this place from the ones like it, in reading order.
        public IEnumerable<string> Words
        {
            get
            {
                foreach (var key in keys) yield return key.word;
            }
        }

        // The first word in the clue that does not fit the place the child tried. Null for the right place.
        public string Missed(ClueSpot tried)
        {
            foreach (var (detail, word) in keys)
                if (tried.Details[detail] != Spot.Details[detail]) return word;
            return null;
        }
    }

    public sealed class ClueTrail
    {
        public string Id { get; }
        public string Treasure { get; }
        public IReadOnlyList<Clue> Clues { get; }

        internal ClueTrail(string id, string treasure, List<Clue> clues)
        {
            Id = id;
            Treasure = treasure;
            Clues = clues.AsReadOnly();
        }
    }

    public sealed class FollowCluesDefinition
    {
        public string ActivityId { get; }
        public int Revision { get; }
        public IReadOnlyList<ClueSpot> Spots { get; }
        // In the order a child follows them, shortest reading first.
        public IReadOnlyList<ClueTrail> Trails { get; }
        public IReadOnlyList<Clue> Clues { get; }

        FollowCluesDefinition(string id, int revision, List<ClueSpot> spots, List<ClueTrail> trails)
        {
            ActivityId = id;
            Revision = revision;
            Spots = spots.AsReadOnly();
            Trails = trails.AsReadOnly();
            var clues = new List<Clue>();
            foreach (var trail in trails) clues.AddRange(trail.Clues);
            Clues = clues.AsReadOnly();
        }

        public ClueSpot FindSpot(string id)
        {
            foreach (var spot in Spots)
                if (spot.Id == id) return spot;
            return null;
        }

        public static FollowCluesDefinition Parse(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) throw new FormatException("Missing clue content.");
            try
            {
                using var document = JsonDocument.Parse(json);
                var root = document.RootElement;
                RequireFields(root, "schemaVersion", "activityId", "revision", "conceptId", "objective",
                    "prerequisites", "language", "spots", "trails");
                Integer(root.GetProperty("schemaVersion"), 1, 1, "schemaVersion");
                var id = Identifier(root.GetProperty("activityId"));
                var revision = Integer(root.GetProperty("revision"), 1, int.MaxValue, "revision");
                Identifier(root.GetProperty("conceptId"));
                Sentence(root.GetProperty("objective"), "objective");
                Identifier(root.GetProperty("language"));
                var prerequisites = new HashSet<string>();
                foreach (var prerequisite in ArrayField(root, "prerequisites").EnumerateArray())
                    Once(prerequisites, Identifier(prerequisite));

                var spots = ReadSpots(ArrayField(root, "spots"));
                var trails = new List<ClueTrail>();
                HashSet<string> ids = new(), treasures = new(), clues = new(), targets = new();
                foreach (var item in ArrayField(root, "trails").EnumerateArray())
                {
                    RequireFields(item, "id", "level", "treasure", "clues");
                    Integer(item.GetProperty("level"), trails.Count + 1, trails.Count + 1, "level");
                    var trail = new ClueTrail(Once(ids, Identifier(item.GetProperty("id"))),
                        Once(treasures, Identifier(item.GetProperty("treasure"))), ReadClues(ArrayField(item, "clues"), spots, clues, targets));
                    trails.Add(trail);
                }
                if (trails.Count == 0) throw new FormatException("Expected a trail.");
                return new FollowCluesDefinition(id, revision, new List<ClueSpot>(spots.Values), trails);
            }
            catch (JsonException exception)
            {
                throw new FormatException("Invalid clue JSON.", exception);
            }
        }

        static Dictionary<string, ClueSpot> ReadSpots(JsonElement list)
        {
            var spots = new Dictionary<string, ClueSpot>();
            foreach (var item in list.EnumerateArray())
            {
                RequireFields(item, "id", "group", "details", "look");
                var id = Identifier(item.GetProperty("id"));
                var details = new Dictionary<string, string>();
                foreach (var detail in Pairs(item.GetProperty("details"))) details.Add(detail.name, detail.word);
                if (!spots.TryAdd(id, new ClueSpot(id, Identifier(item.GetProperty("group")),
                    Sentence(item.GetProperty("look"), id), details))) throw new FormatException("Duplicate spot " + id);
            }
            return spots;
        }

        static List<Clue> ReadClues(JsonElement list, Dictionary<string, ClueSpot> spots, HashSet<string> ids, HashSet<string> targets)
        {
            var clues = new List<Clue>();
            foreach (var item in list.EnumerateArray())
            {
                RequireFields(item, "id", "spot", "text", "keys");
                var id = Once(ids, Identifier(item.GetProperty("id")));
                var target = Identifier(item.GetProperty("spot"));
                if (!spots.TryGetValue(target, out var spot)) throw new FormatException("Unknown spot " + target);
                // A place that has already been found would give a later clue away.
                Once(targets, target);
                var text = Sentence(item.GetProperty("text"), id);
                var keys = Pairs(item.GetProperty("keys"));
                foreach (var (_, word) in keys)
                    if (!Regex.IsMatch(text, @"\b" + Regex.Escape(word) + @"\b"))
                        throw new FormatException($"The clue {id} does not say {word}.");
                var clue = new Clue(id, spot, text, keys);
                CheckChoices(clue, spots.Values);
                clues.Add(clue);
            }
            if (clues.Count == 0) throw new FormatException("Expected a clue.");
            return clues;
        }

        // Reading has to matter. Every clue needs places that look alike, and a word that rules each of them out.
        static void CheckChoices(Clue clue, IEnumerable<ClueSpot> spots)
        {
            var others = 0;
            foreach (var spot in spots)
            {
                if (spot.Group != clue.Spot.Group || spot == clue.Spot) continue;
                others++;
                foreach (var detail in clue.Spot.Details.Keys)
                    if (!spot.Details.ContainsKey(detail)) throw new FormatException($"{spot.Id} has no {detail}.");
                string word;
                try
                {
                    word = clue.Missed(spot);
                }
                catch (KeyNotFoundException)
                {
                    throw new FormatException($"The clue {clue.Id} names an unknown detail.");
                }
                if (word == null) throw new FormatException($"The clue {clue.Id} also fits {spot.Id}.");
            }
            if (others == 0) throw new FormatException($"The clue {clue.Id} leaves nothing to choose.");
        }

        static List<(string name, string word)> Pairs(JsonElement item)
        {
            if (item.ValueKind != JsonValueKind.Object) throw new FormatException("Expected details.");
            var pairs = new List<(string, string)>();
            var names = new HashSet<string>();
            foreach (var property in item.EnumerateObject())
                pairs.Add((Once(names, property.Name), Identifier(property.Value)));
            if (pairs.Count == 0) throw new FormatException("Expected at least one detail.");
            return pairs;
        }

        static string Once(HashSet<string> seen, string id) =>
            seen.Add(id) ? id : throw new FormatException("Duplicate " + id);
    }
}
