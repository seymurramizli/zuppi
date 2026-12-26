using System;
using UnityEngine.SceneManagement;
using Zuppi.Saves;

namespace Zuppi.Exploration
{
    // Saves each step of a mission before the forest shows it, and helps the child when a save fails.
    public sealed class StorySaver
    {
        readonly ForestJournal journal;
        readonly NotePanel note;
        readonly Action refresh;
        readonly Action changed;
        readonly string scene;
        Func<GameSnapshot, GameSnapshot> pending;
        Action adopt;
        Action after;
        // A change saved while the app was paused, shown when the child returns.
        Action saved;

        // Boards and clues step aside when a child walks away from an unsaved change.
        public bool Aside { get; set; }
        public bool Waiting => pending != null;
        public bool Unsaved => Waiting || journal.Unsaved;

        public StorySaver(ForestJournal journal, NotePanel note, string scene, Action refresh, Action changed)
        {
            this.journal = journal;
            this.note = note;
            this.scene = scene;
            this.refresh = refresh;
            this.changed = changed;
        }

        // Without a change there is nothing to save. The forest changes only when the new state is safe.
        public void Try(Func<GameSnapshot, GameSnapshot> change, Action onSaved, Action then)
        {
            if (Waiting)
            {
                Trouble();
                return;
            }
            if (change != null)
            {
                if (!journal.Commit(change(journal.Current)))
                {
                    pending = change;
                    adopt = onSaved;
                    after = then;
                    Trouble();
                    return;
                }
                onSaved();
            }
            refresh();
            then?.Invoke();
            changed();
        }

        public void Trouble()
        {
            note.Ask("Zuppi", "We couldn't save yet.", "Retry", Retry, "Explore", () =>
            {
                Aside = true;
                refresh();
            });
            refresh();
            changed();
        }

        public void Retry()
        {
            // Trying again cannot help once another adventure is there. Open that one.
            if (journal.Replaced)
            {
                SceneManager.LoadScene(scene);
                return;
            }
            if (!Waiting)
            {
                journal.Retry();
                refresh();
                changed();
                return;
            }
            var (next, onSaved, then) = Take();
            Aside = false;
            Try(next, onSaved, then);
        }

        (Func<GameSnapshot, GameSnapshot>, Action, Action) Take()
        {
            var taken = (pending, adopt, after);
            pending = null;
            adopt = after = null;
            return taken;
        }

        // Pausing may be the last chance to save. What the change shows waits for the child to return.
        public void Flush()
        {
            if (!Waiting)
            {
                if (journal.Unsaved) journal.Retry();
                return;
            }
            if (!journal.Commit(pending(journal.Current))) return;
            var (_, onSaved, then) = Take();
            onSaved();
            saved = then ?? (() => { });
        }

        public void Return()
        {
            if (saved == null) return;
            var then = saved;
            saved = null;
            // Only the message about saving can be open here, and it no longer applies.
            if (note.Open) note.Clear();
            refresh();
            then();
            changed();
        }
    }
}
