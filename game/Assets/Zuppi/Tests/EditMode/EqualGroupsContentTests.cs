using System;
using System.IO;
using System.Text.Json;
using NUnit.Framework;
using UnityEngine;
using Zuppi.Rules.Learning;

namespace Zuppi.Rules.Tests
{
    static class ActivityFixture
    {
        public static string Json => File.ReadAllText(Path.Combine(Application.dataPath,
            "..", "..", "docs", "examples", "equal-groups.json"));

        public static EqualGroupsDefinition Read() => EqualGroupsDefinition.Parse(Json);

        // Keep the mutations independent of the review fixture's indentation.
        public static string CompactJson()
        {
            using var json = JsonDocument.Parse(Json);
            return JsonSerializer.Serialize(json.RootElement);
        }

        // Recreate the data without relying on object identity or a live session.
        public static T RoundTrip<T>(T record)
        {
            var options = new JsonSerializerOptions { IncludeFields = true };
            return JsonSerializer.Deserialize<T>(JsonSerializer.Serialize(record, options), options);
        }
    }

    public class EqualGroupsContentTests
    {
        [Test]
        public void ReviewFixtureKeepsBothLayoutsAndChoiceOrder()
        {
            var definition = ActivityFixture.Read();
            Assert.That(definition.ActivityId, Is.EqualTo(BridgeSession.ActivityId));
            Assert.That(definition.Revision, Is.EqualTo(BridgeSession.Revision));
            Assert.That(definition.Plans.Count, Is.EqualTo(2));
            var small = definition.Plans[0];
            var large = definition.Plans[1];
            Assert.That((small.Id, small.Level, small.Groups, small.PerGroup, small.Total),
                Is.EqualTo(("two-bundles", 1, 2, 3, 6)));
            Assert.That((large.Id, large.Level, large.Groups, large.PerGroup, large.Total),
                Is.EqualTo(("three-bundles", 2, 3, 4, 12)));
            Assert.That(small.Choices, Is.EqualTo(new[] { 5, 6, 3 }));
            Assert.That(large.Choices, Is.EqualTo(new[] { 12, 4, 7 }));
        }

        [TestCase(null)]
        [TestCase("{")]
        [TestCase("[]")]
        [TestCase("{}")]
        public void MissingOrMalformedDefinitionIsRejected(string json)
        {
            Assert.Throws<FormatException>(() => EqualGroupsDefinition.Parse(json));
        }

        [TestCase("\"schemaVersion\":1", "\"schemaVersion\":2")]
        [TestCase("\"revision\":1", "\"revision\":1, \"revision\":1")]
        [TestCase("\"revision\":1", "\"other\":1, \"revision\":1")]
        [TestCase("\"revision\":1", "\"revision\":1.5")]
        [TestCase("\"level\":2", "\"level\":1")]
        [TestCase("three-bundles", "two-bundles")]
        [TestCase("three-bundles", "Bad ID")]
        [TestCase("\"math.count-to-12\"", "\"math.count-to-12\", \"math.count-to-12\"")]
        [TestCase("outline-one-group", "unknown-hint")]
        [TestCase("\"groups\":3", "\"groups\":4")]
        [TestCase("\"perGroup\":3", "\"perGroup\":2")]
        [TestCase("[5,6,3]", "[5,4,3]")]
        [TestCase("[5,6,3]", "[6,6,3]")]
        [TestCase("[5,6,3]", "[1,6,3]")]
        [TestCase("[5,6,3]", "[5,6]")]
        [TestCase("[5,6,3]", "null")]
        public void InvalidDefinitionIsRejected(string original, string invalid)
        {
            var json = ActivityFixture.CompactJson();
            Assert.That(json, Does.Contain(original));
            Assert.Throws<FormatException>(() => EqualGroupsDefinition.Parse(json.Replace(original, invalid)));
        }

        [Test]
        public void EvaluationUsesTheDefinitionInsteadOfFixedAnswers()
        {
            var json = ActivityFixture.CompactJson().Replace("\"perGroup\":3", "\"perGroup\":4")
                .Replace("[5,6,3]", "[4,8,6]").Replace("\"revision\":1", "\"revision\":2");
            var session = new EqualGroupsSession(EqualGroupsDefinition.Parse(json)).ChoosePlan("two-bundles");
            var wrong = session.Select(6).Check();
            Assert.That(wrong.Record.Feedback, Is.EqualTo(Cue.Sum));
            Assert.That(wrong.Select(8).Check().Record.Outcome, Is.EqualTo(Outcome.Retried));
        }
    }
}
