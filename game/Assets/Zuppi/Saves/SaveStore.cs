using System;
using System.IO;
using System.Linq;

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
        readonly Func<GameSnapshot, bool> supported;
        // What each slot held when it was last read or written here. Null when it was absent.
        readonly byte[][] seen = new byte[2][];
        long generation;
        int target;
        int? blockedSlot;
        bool open;

        // A save is supported when this version has the content it was made with.
        public SaveStore(string folder, Func<GameSnapshot, bool> valid, Func<GameSnapshot, bool> supported = null)
        {
            this.folder = folder;
            this.valid = valid;
            this.supported = supported ?? (_ => true);
        }

        // A different adventure appeared after launch, as when storage was not ready. Loading again opens it.
        public bool Replaced { get; private set; }

        string Slot(int index) => Path.Combine(folder, Slots[index]);

        public LoadStatus Load(out GameSnapshot snapshot)
        {
            snapshot = GameSnapshot.New;
            open = false;
            generation = 0;
            target = 0;
            var damaged = false;
            var newer = false;
            blockedSlot = null;
            Replaced = false;
            for (var i = 0; i < Slots.Length; i++)
            {
                try
                {
                    seen[i] = Contents(i);
                    if (seen[i] == null) continue;
                    var candidate = SnapshotCodec.Read(seen[i]);
                    if (!supported(candidate)) throw new NewerSaveException();
                    if (!valid(candidate)) throw new FormatException("Inconsistent save.");
                    if (candidate.Generation <= generation) continue;
                    generation = candidate.Generation;
                    snapshot = candidate;
                    target = 1 - i;
                }
                catch (FormatException)
                {
                    damaged = true;
                }
                catch (NewerSaveException)
                {
                    newer = true;
                }
                catch (Exception problem) when (IsStorage(problem))
                {
                    blockedSlot = i;
                }
            }
            // Never write over data this version cannot understand, or when nothing could be read.
            if (newer || generation == 0 && (damaged || blockedSlot.HasValue))
            {
                snapshot = GameSnapshot.New;
                return LoadStatus.Unreadable;
            }
            open = true;
            if (generation == 0) return LoadStatus.FirstLaunch;
            if (blockedSlot.HasValue)
            {
                // Leave the blocked file alone. It may be one save ahead, so count past it.
                target = 1 - blockedSlot.Value;
                generation++;
            }
            return damaged || blockedSlot.HasValue ? LoadStatus.Recovered : LoadStatus.Loaded;
        }

        // Opens the file instead of asking whether it exists, because blocked storage also answers no.
        byte[] Contents(int index)
        {
            try
            {
                return File.ReadAllBytes(Slot(index));
            }
            catch (Exception problem) when (problem is FileNotFoundException || problem is DirectoryNotFoundException)
            {
                return null;
            }
        }

        // Keeps the files as they are for the rest of the session.
        public void Protect() => open = false;

        // Returns false when the device could not store the snapshot. The previous save stays in place.
        public bool Save(GameSnapshot snapshot)
        {
            if (!open) return false;
            snapshot.Generation = generation + 1;
            try
            {
                var empty = false;
                for (var i = 0; i < Slots.Length; i++)
                {
                    if (i == blockedSlot) continue;
                    var now = Contents(i);
                    if (i == target) empty = now == null;
                    if (now == null || seen[i] != null && now.SequenceEqual(seen[i])) continue;
                    Replaced = true;
                    return false;
                }
                Directory.CreateDirectory(folder);
                var draft = Path.Combine(folder, Draft);
                var bytes = SnapshotCodec.Write(snapshot);
                using (var file = new FileStream(draft, FileMode.Create, FileAccess.Write))
                {
                    file.Write(bytes, 0, bytes.Length);
                    file.Flush(true);
                }
                if (!valid(SnapshotCodec.Read(File.ReadAllBytes(draft)))) return false;
                // Moving fails if a file has appeared in the empty slot since the check above.
                if (empty) File.Move(draft, Slot(target));
                else File.Replace(draft, Slot(target), null);
                seen[target] = bytes;
            }
            catch (Exception problem) when (problem is FormatException || IsStorage(problem))
            {
                return false;
            }
            generation++;
            // With one slot blocked, keep using the other.
            if (blockedSlot != 1 - target) target = 1 - target;
            return true;
        }

        static bool IsStorage(Exception problem) =>
            problem is IOException || problem is UnauthorizedAccessException;
    }
}
