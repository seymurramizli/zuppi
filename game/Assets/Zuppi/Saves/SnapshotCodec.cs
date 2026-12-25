using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using Zuppi.Rules;
using Zuppi.Rules.Learning;

namespace Zuppi.Saves
{
    // The file came from a later version of the game. Keep it untouched.
    // The save needs a different version of the game or its content.
    public sealed class NewerSaveException : Exception { }

    // Fields are read and written by hand so an ahead-of-time phone build needs no reflection.
    public static class SnapshotCodec
    {
        public const int Version = 1;
        // Far beyond real play. A larger number would leave no room for the next save.
        const long LastGeneration = long.MaxValue / 2;

        public static byte[] Write(GameSnapshot snapshot)
        {
            using var stream = new MemoryStream();
            using (var json = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = true }))
            {
                json.WriteStartObject();
                json.WriteNumber("schemaVersion", Version);
                json.WriteNumber("generation", snapshot.Generation);
                json.WriteString("landmark", snapshot.Landmark);

                if (snapshot.Avatar is { } avatar)
                {
                    json.WriteStartObject("avatar");
                    json.WriteString("skin", avatar.Skin);
                    json.WriteString("style", avatar.Style);
                    json.WriteString("hair", avatar.Hair);
                    json.WriteString("outfit", avatar.Outfit);
                    json.WriteEndObject();
                }
                else json.WriteNull("avatar");

                json.WriteStartObject("preferences");
                json.WriteNumber("textSize", snapshot.Preferences.TextSize);
                json.WriteBoolean("largeControls", snapshot.Preferences.LargeControls);
                json.WriteNumber("cameraSpeed", snapshot.Preferences.CameraSpeed);
                json.WriteBoolean("reducedEffects", snapshot.Preferences.ReducedEffects);
                json.WriteNumber("musicVolume", snapshot.Preferences.MusicVolume);
                json.WriteNumber("effectsVolume", snapshot.Preferences.EffectsVolume);
                json.WriteNumber("voiceVolume", snapshot.Preferences.VoiceVolume);
                json.WriteBoolean("readAloud", snapshot.Preferences.ReadAloud);
                json.WriteBoolean("tapToWalk", snapshot.Preferences.TapToWalk);
                json.WriteBoolean("subtitles", snapshot.Preferences.Subtitles);
                json.WriteBoolean("simpleScreen", snapshot.Preferences.SimpleScreen);
                json.WriteEndObject();

                var bridge = snapshot.Bridge;
                json.WriteStartObject("mission");
                json.WriteString("id", bridge.MissionId);
                json.WriteBoolean("accepted", bridge.Accepted);
                json.WriteBoolean("foundStack", bridge.FoundStack);
                json.WriteBoolean("completed", bridge.Completed);
                json.WriteString("ownedReward", bridge.OwnedRewardId);
                json.WriteBoolean("boardOpen", bridge.BoardOpen);
                if (bridge.Activity is { } activity)
                {
                    json.WriteStartObject("activity");
                    json.WriteString("id", activity.ActivityId);
                    json.WriteNumber("revision", activity.Revision);
                    json.WriteString("plan", activity.PlanId);
                    if (activity.Selection.HasValue) json.WriteNumber("selection", activity.Selection.Value);
                    else json.WriteNull("selection");
                    json.WriteNumber("hintStep", activity.HintStep);
                    json.WriteNumber("submissions", activity.Submissions);
                    json.WriteNumber("singleGroupErrors", activity.SingleGroupErrors);
                    json.WriteNumber("sumErrors", activity.SumErrors);
                    json.WriteString("feedback", activity.Feedback.ToString());
                    json.WriteString("outcome", activity.Outcome.ToString());
                    json.WriteEndObject();
                }
                else json.WriteNull("activity");
                json.WriteEndObject();
                json.WriteEndObject();
            }
            return stream.ToArray();
        }

        public static GameSnapshot Read(byte[] bytes)
        {
            try
            {
                using var document = JsonDocument.Parse(bytes);
                var root = document.RootElement;
                if (root.ValueKind != JsonValueKind.Object) throw new FormatException("Expected a save.");
                var version = root.GetProperty("schemaVersion").GetInt32();
                if (version > Version) throw new NewerSaveException();
                if (version != Version) throw new FormatException("Unknown save version.");

                var snapshot = new GameSnapshot
                {
                    Generation = root.GetProperty("generation").GetInt64(),
                    Landmark = root.GetProperty("landmark").GetString()
                };
                if (snapshot.Generation < 1 || snapshot.Generation > LastGeneration) throw new FormatException("Invalid generation.");

                var avatar = root.GetProperty("avatar");
                if (avatar.ValueKind != JsonValueKind.Null)
                    snapshot.Avatar = new AvatarChoice
                    {
                        Skin = avatar.GetProperty("skin").GetString(),
                        Style = avatar.GetProperty("style").GetString(),
                        Hair = avatar.GetProperty("hair").GetString(),
                        Outfit = avatar.GetProperty("outfit").GetString()
                    };

                var preferences = root.GetProperty("preferences");
                snapshot.Preferences = new Preferences
                {
                    TextSize = Step(preferences.GetProperty("textSize")),
                    LargeControls = preferences.GetProperty("largeControls").GetBoolean(),
                    CameraSpeed = Step(preferences.GetProperty("cameraSpeed")),
                    ReducedEffects = preferences.GetProperty("reducedEffects").GetBoolean(),
                    MusicVolume = Volume(preferences, "musicVolume", Preferences.Default.MusicVolume),
                    EffectsVolume = Volume(preferences, "effectsVolume", Preferences.Default.EffectsVolume),
                    VoiceVolume = Volume(preferences, "voiceVolume", Preferences.Default.VoiceVolume),
                    // Saves from before this choice start with it on, as a new game does.
                    ReadAloud = preferences.TryGetProperty("readAloud", out var aloud) ? aloud.GetBoolean() : Preferences.Default.ReadAloud,
                    TapToWalk = preferences.TryGetProperty("tapToWalk", out var taps) && taps.GetBoolean(),
                    Subtitles = preferences.TryGetProperty("subtitles", out var words) ? words.GetBoolean() : Preferences.Default.Subtitles,
                    SimpleScreen = preferences.TryGetProperty("simpleScreen", out var simple) && simple.GetBoolean()
                };

                var mission = root.GetProperty("mission");
                snapshot.Bridge = new BridgeRecord
                {
                    MissionId = mission.GetProperty("id").GetString(),
                    Accepted = mission.GetProperty("accepted").GetBoolean(),
                    FoundStack = mission.GetProperty("foundStack").GetBoolean(),
                    Completed = mission.GetProperty("completed").GetBoolean(),
                    OwnedRewardId = mission.GetProperty("ownedReward").GetString(),
                    BoardOpen = mission.GetProperty("boardOpen").GetBoolean()
                };
                var activity = mission.GetProperty("activity");
                if (activity.ValueKind != JsonValueKind.Null)
                {
                    var selection = activity.GetProperty("selection");
                    snapshot.Bridge.Activity = new EqualGroupsRecord
                    {
                        ActivityId = activity.GetProperty("id").GetString(),
                        Revision = activity.GetProperty("revision").GetInt32(),
                        PlanId = activity.GetProperty("plan").GetString(),
                        Selection = selection.ValueKind == JsonValueKind.Null ? null : selection.GetInt32(),
                        HintStep = activity.GetProperty("hintStep").GetInt32(),
                        Submissions = activity.GetProperty("submissions").GetInt32(),
                        SingleGroupErrors = activity.GetProperty("singleGroupErrors").GetInt32(),
                        SumErrors = activity.GetProperty("sumErrors").GetInt32(),
                        Feedback = Named<Cue>(activity.GetProperty("feedback")),
                        Outcome = Named<Outcome>(activity.GetProperty("outcome"))
                    };
                }
                // Another version's content has a name and a revision. Anything else is damage.
                if (string.IsNullOrEmpty(snapshot.Bridge.MissionId) || snapshot.Bridge.Activity is { } saved &&
                    (string.IsNullOrEmpty(saved.ActivityId) || saved.Revision < 1)) throw new FormatException("Invalid mission.");
                return snapshot;
            }
            catch (Exception problem) when (problem is JsonException || problem is KeyNotFoundException ||
                problem is InvalidOperationException)
            {
                throw new FormatException("Unreadable save.", problem);
            }
        }

        // Saves made before the game had sound do not have levels.
        static int Volume(JsonElement preferences, string name, int usual) =>
            preferences.TryGetProperty(name, out var volume) ? Step(volume, 10) : usual;

        static int Step(JsonElement value, int last = 2)
        {
            var step = value.GetInt32();
            return step >= 0 && step <= last ? step : throw new FormatException("Invalid preference.");
        }

        static T Named<T>(JsonElement value) where T : struct
        {
            var name = value.GetString();
            // Enum parsing also accepts numbers. Saves store names only.
            return Enum.TryParse<T>(name, out var found) && found.ToString() == name
                ? found : throw new FormatException("Unknown " + typeof(T).Name);
        }
    }
}
