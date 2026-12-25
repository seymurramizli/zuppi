using System;
using System.IO;
using UnityEngine;
using Zuppi.Saves;

namespace Zuppi.Exploration
{
    // The scene's copy of the save. Presentation asks it to keep changes and never touches files.
    public sealed class ForestJournal
    {
        // Tests point this at a temporary folder so they never touch a real adventure.
        public static string Folder { get; set; }

        readonly SaveStore store;
        GameSnapshot current;

        public GameSnapshot Current => current;
        public LoadStatus Status { get; private set; }
        public bool Unsaved { get; private set; }
        public bool Replaced => store.Replaced;

        public ForestJournal(Func<GameSnapshot, bool> valid, Func<GameSnapshot, bool> supported)
        {
            store = new SaveStore(Folder ?? Path.Combine(Application.persistentDataPath, "Saves"), valid, supported);
            Status = store.Load(out current);
        }

        // Mission progress counts only once it is on disk.
        public bool Commit(GameSnapshot next)
        {
            Unsaved = !store.Save(next);
            if (!Unsaved) current = next;
            return !Unsaved;
        }

        // Preferences and places apply at once and are retried with the next save.
        public void Keep(GameSnapshot next)
        {
            current = next;
            Unsaved = !store.Save(next);
        }

        public void Retry() => Keep(current);

        // Leaves the files alone when the saved mission cannot be checked.
        public void Protect() => store.Protect();

        // A fresh explorer and mission. Settings stay, because they suit the person and the phone.
        // Returns false and keeps the present adventure when the new one cannot be stored.
        public bool StartOver()
        {
            var next = GameSnapshot.New;
            next.Preferences = current.Preferences;
            if (!store.Save(next)) return false;
            current = next;
            Unsaved = false;
            return true;
        }
    }
}
