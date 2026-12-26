using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Text.Json;
using static Zuppi.Rules.Learning.ContentFields;

namespace Zuppi.Rules.Learning
{
    public sealed class EqualGroupsPlan
    {
        public string Id { get; }
        public int Level { get; }
        public int Groups { get; }
        public int PerGroup { get; }
        public int Total => Groups * PerGroup;
        public ReadOnlyCollection<int> Choices { get; }

        internal EqualGroupsPlan(string id, int level, int groups, int perGroup, int[] choices)
        {
            Id = id;
            Level = level;
            Groups = groups;
            PerGroup = perGroup;
            Choices = Array.AsReadOnly(choices);
        }

        public bool Offers(int value) => Choices.Contains(value);
    }

    public sealed class EqualGroupsDefinition
    {
        public string ActivityId { get; }
        public int Revision { get; }
        public IReadOnlyList<EqualGroupsPlan> Plans { get; }

        EqualGroupsDefinition(string id, int revision, List<EqualGroupsPlan> plans)
        {
            ActivityId = id;
            Revision = revision;
            Plans = plans.AsReadOnly();
        }

        public EqualGroupsPlan FindPlan(string id)
        {
            foreach (var plan in Plans)
                if (plan.Id == id) return plan;
            return null;
        }

        public static EqualGroupsDefinition Parse(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) throw new FormatException("Missing equal groups content.");
            try
            {
                using var document = JsonDocument.Parse(json);
                var root = document.RootElement;
                RequireFields(root, "schemaVersion", "activityId", "revision", "conceptId", "objective",
                    "prerequisites", "hints", "variants");
                Integer(root.GetProperty("schemaVersion"), 1, 1, "schemaVersion");
                var id = Identifier(root.GetProperty("activityId"));
                var revision = Integer(root.GetProperty("revision"), 1, int.MaxValue, "revision");
                Identifier(root.GetProperty("conceptId"));
                Sentence(root.GetProperty("objective"), "objective");

                var prerequisites = new HashSet<string>();
                foreach (var prerequisite in ArrayField(root, "prerequisites").EnumerateArray())
                    if (!prerequisites.Add(Identifier(prerequisite)))
                        throw new FormatException("Duplicate prerequisite.");

                var hints = ArrayField(root, "hints");
                if (hints.GetArrayLength() != 2 || !IsText(hints[0], "outline-one-group") ||
                    !IsText(hints[1], "show-repeated-addition"))
                    throw new FormatException("Unsupported hint sequence.");

                var plans = new List<EqualGroupsPlan>();
                var ids = new HashSet<string>();
                var levels = new HashSet<int>();
                foreach (var variant in ArrayField(root, "variants").EnumerateArray())
                {
                    var plan = ReadPlan(variant);
                    if (!ids.Add(plan.Id) || !levels.Add(plan.Level))
                        throw new FormatException("Duplicate plan ID or level.");
                    plans.Add(plan);
                }
                if (plans.Count < 2) throw new FormatException("Expected at least two plans.");
                plans.Sort((a, b) => a.Level.CompareTo(b.Level));
                return new EqualGroupsDefinition(id, revision, plans);
            }
            catch (JsonException exception)
            {
                throw new FormatException("Invalid equal groups JSON.", exception);
            }
        }

        static EqualGroupsPlan ReadPlan(JsonElement variant)
        {
            RequireFields(variant, "id", "level", "groups", "perGroup", "choices");
            var id = Identifier(variant.GetProperty("id"));
            var level = Integer(variant.GetProperty("level"), 1, int.MaxValue, "level");
            var groups = Integer(variant.GetProperty("groups"), 2, 3, "groups");
            var size = Integer(variant.GetProperty("perGroup"), 2, 4, "perGroup");
            var values = ArrayField(variant, "choices");
            var expected = new HashSet<int> { groups * size, size, groups + size };
            if (expected.Count != 3 || values.GetArrayLength() != expected.Count)
                throw new FormatException("Expected three distinct choices for " + id);

            var choices = new int[expected.Count];
            for (var i = 0; i < choices.Length; i++)
            {
                choices[i] = Integer(values[i], 1, 12, "choice");
                if (!expected.Remove(choices[i])) throw new FormatException("Invalid choices for " + id);
            }
            return new EqualGroupsPlan(id, level, groups, size, choices);
        }
    }
}
