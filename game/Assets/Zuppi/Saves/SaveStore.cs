using System;
using System.IO;

namespace Zuppi.Saves
{
    public enum LoadStatus { FirstLaunch, Loaded, Recovered, Unreadable }

    // Keeps two complete saves and replaces the older one, so an interrupted write never costs the last good save.
    public sealed class SaveStore
    {
        static readonly string[] Slots = { "zuppi-save-a.json", "zuppi-save-b.json" };
        const string Draft = "zuppi-save.tmp";

        readonly string folder;
        readonly Func<GameSnapshot, bool> valid;
        long generation;
        int target;
        bool open;

        public SaveStore(string folder, Func<GameSnapshot, bool> valid)
        {
            this.folder = folder;
            this.valid = valid;
        }

        string Slot(int index) => Path.Combine(folder, Slots[index]);

        public LoadStatus Load(out GameSnapshot snapshot)
        {
            snapshot = GameSnapshot.New;
            open = false;
            generation = 0;
            target = 0;
            int found = 0, damaged = 0;
            for (var i = 0; i < Slots.Length; i++)
            {
                if (!File.Exists(Slot(i))) continue;
                found++;
                try
                {
                    var candidate = SnapshotCodec.Read(File.ReadAllBytes(Slot(i)));
                    if (!valid(candidate)) throw new FormatException("Inconsistent save.");
                    if (candidate.Generation <= generation) continue;
                    generation = candidate.Generation;
                    snapshot = candidate;
                    target = 1 - i;
                }
                catch (FormatException)
                {
                    damaged++;
                }
                catch (Exception problem) when (problem is NewerSaveException || IsStorage(problem))
                {
                    // Never write over data this version cannot understand or reach.
                    snapshot = GameSnapshot.New;
                    return LoadStatus.Unreadable;
                }
            }
            if (found > 0 && damaged == found) return LoadStatus.Unreadable;
            open = true;
            return found == 0 ? LoadStatus.FirstLaunch : damaged > 0 ? LoadStatus.Recovered : LoadStatus.Loaded;
        }

        // Returns false when the device could not store the snapshot. The previous save stays in place.
        public bool Save(GameSnapshot snapshot)
        {
            if (!open) return false;
            snapshot.Generation = generation + 1;
            try
            {
                Directory.CreateDirectory(folder);
                var draft = Path.Combine(folder, Draft);
                using (var file = new FileStream(draft, FileMode.Create, FileAccess.Write))
                {
                    var bytes = SnapshotCodec.Write(snapshot);
                    file.Write(bytes, 0, bytes.Length);
                    file.Flush(true);
                }
                if (!valid(SnapshotCodec.Read(File.ReadAllBytes(draft)))) return false;
                if (File.Exists(Slot(target))) File.Replace(draft, Slot(target), null);
                else File.Move(draft, Slot(target));
            }
            catch (Exception problem) when (problem is FormatException || IsStorage(problem))
            {
                return false;
            }
            generation++;
            target = 1 - target;
            return true;
        }

        static bool IsStorage(Exception problem) =>
            problem is IOException || problem is UnauthorizedAccessException;
    }
}
