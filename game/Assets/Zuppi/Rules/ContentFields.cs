using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Zuppi.Rules.Learning
{
    // Strict readers shared by every activity definition. Anything unexpected is refused before play.
    static class ContentFields
    {
        public static void RequireFields(JsonElement item, params string[] names)
        {
            if (item.ValueKind != JsonValueKind.Object) throw new FormatException("Expected an object.");
            var missing = new HashSet<string>(names);
            foreach (var property in item.EnumerateObject())
                if (!missing.Remove(property.Name)) throw new FormatException("Unexpected or duplicate field: " + property.Name);
            if (missing.Count > 0) throw new FormatException("Missing fields: " + string.Join(", ", missing));
        }

        public static JsonElement ArrayField(JsonElement item, string name)
        {
            var value = item.GetProperty(name);
            if (value.ValueKind != JsonValueKind.Array) throw new FormatException("Expected an array for " + name);
            return value;
        }

        public static int Integer(JsonElement value, int min, int max, string name)
        {
            if (value.ValueKind != JsonValueKind.Number || !value.TryGetInt32(out var number) ||
                number < min || number > max) throw new FormatException("Invalid integer for " + name);
            return number;
        }

        public static string Identifier(JsonElement value)
        {
            if (value.ValueKind != JsonValueKind.String || !Regex.IsMatch(value.GetString(), @"\A[a-z][a-z0-9.-]*\z"))
                throw new FormatException("Invalid content identifier.");
            return value.GetString();
        }

        public static string Sentence(JsonElement value, string name)
        {
            if (value.ValueKind != JsonValueKind.String || string.IsNullOrWhiteSpace(value.GetString()))
                throw new FormatException("Missing words for " + name);
            return value.GetString();
        }

        public static bool IsText(JsonElement element, string expected) =>
            element.ValueKind == JsonValueKind.String && element.GetString() == expected;
    }
}
