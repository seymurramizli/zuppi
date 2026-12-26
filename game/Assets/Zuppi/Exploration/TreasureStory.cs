using System;
using UnityEngine;
using UnityEngine.UI;
using Zuppi.Rules;
using Zuppi.Rules.Learning;

namespace Zuppi.Exploration
{
    // Turns visits across the bridge into treasure trail rules, and shows only what has been saved.
    public sealed class TreasureStory : MonoBehaviour
    {
        const string Basket = "basket", Note = "Rolled-up note";
        // Seconds to watch a door or chest open before words cover it.
        const float Look = 1.2f;

        [SerializeField] TextAsset content;
        [SerializeField] ForestFocus focus;
        [SerializeField] NotePanel note;
        [SerializeField] ClueCard card;
        [SerializeField] BoardVoice voice;
        [SerializeField] ClueSpotView[] spots;
        // The note that sticks out of the basket.
        [SerializeField] GameObject scroll;
        [SerializeField] GameObject patch;
        [SerializeField] Sprite patchPicture;
        [SerializeField] GameObject ring;
        [SerializeField] TrailButton read;
        [SerializeField] RectTransform goalWords;

        FollowCluesDefinition definition;
        TreasureSession session;
        StorySaver saver;
        Action uncovered;
        Action changed;
        Func<bool> still;
        float goalWidth;
        // The first look at the saved wood shows it as it was, with nothing moving.
        bool shown;

        public bool Open => card.Open;
        bool Following => session?.Clue != null;
        bool Offering => session != null && session.Clue == null && !session.Finished;

        public bool Ready => focus && note && card && card.Ready && voice && scroll && patch && patchPicture && ring && read && goalWords &&
            spots != null && spots.Length > 0 && Array.TrueForAll(spots, spot => spot && spot.Ready);

        public string Goal => session == null ? "" : Following ? $"Clue {session.Step} of {session.Trail.Clues.Count}" :
            session.FoundNote ? "" : "Look in the basket across the bridge.";

        public string Advice => session == null ? "We can cross again! Thank you." :
            Following ? "We can cross again! Good luck with your clue." :
            session.Finished ? "You found every treasure in the wood!" :
            session.FoundNote ? "There's another note in the basket." : "We can cross again! What's in that basket over there?";

        public Vector3? Pointing => Following && session.Clue.Shown ? Spot(session.Clue.Clue.Spot.Id).transform.position : (Vector3?)null;

        public void Bind(StorySaver storySaver, Action onUncovered, Func<bool> reducedEffects, Action onChanged)
        {
            saver = storySaver;
            uncovered = onUncovered;
            still = reducedEffects;
            changed = onChanged;
            goalWidth = goalWords.sizeDelta.x;
            ReadContent();
            card.Bind(Close, Listen, () => Help(session.Hint()), () => Help(session.ShowMe()));
            read.onClick.AddListener(() =>
            {
                OpenCard(false, 0);
                changed();
            });
        }

        // Without its clues the wood is still a place to explore, and a saved trail stays as it was.
        void ReadContent()
        {
            try
            {
                var clues = FollowCluesDefinition.Parse(content ? content.text : null);
                if (!TreasureSession.Supports(clues)) throw new FormatException("They are for another version of the game.");
                foreach (var spot in clues.Spots)
                    if (!Spot(spot.Id)) throw new FormatException(spot.Id + " is not in the wood.");
                definition = clues;
            }
            catch (FormatException problem)
            {
                Debug.LogWarning("The treasure trail is closed. " + problem.Message, this);
            }
        }

        public bool Valid(TreasureRecord record) => definition == null || TreasureSession.TryResume(definition, record, out _);

        public void Restore(TreasureRecord record)
        {
            session = null;
            if (definition != null && !TreasureSession.TryResume(definition, record, out session))
                session = new TreasureSession(definition);
        }

        ClueSpotView Spot(string id) => Array.Find(spots, spot => spot.Id == id);

        public void Visit(string place)
        {
            if (place == Basket) LookInBasket();
            else if (session == null) note.Tell("Zuppi", "What a nice place!");
            else LookAt(session.Definition.FindSpot(place));
        }

        void LookInBasket()
        {
            if (session == null || session.Finished) note.Tell("Basket", "The basket is empty now.");
            else if (Following) OpenCard(false, 0);
            else if (session.FoundNote) Offer("Another note! Shall we follow it?");
            else Try(session.FindNote(), () => Offer("A note! It could lead to treasure."));
        }

        void Offer(string words) => note.Ask(Note, words, "Read", () => Try(session.Follow(), () => OpenCard(false, 0)), "Later", null);

        void LookAt(ClueSpot spot)
        {
            // The clue may be about somewhere else, or there may be no clue at all. Looking is always fine.
            if (!Following || !session.Clue.Chooses(spot))
            {
                note.Tell("Zuppi", Treasure(spot) ?? spot.Look);
                return;
            }
            var step = session.Step;
            var trail = session.Trail;
            if (!session.Clue.Leads(spot))
            {
                Try(session.Try(spot.Id), () =>
                {
                    saver.Aside = false;
                    card.Miss(session.Clue, step, trail.Clues.Count);
                });
                return;
            }
            var first = session.OwnedRewardId == null;
            Try(session.Try(spot.Id), () =>
            {
                uncovered();
                if (Following) OpenCard(true, still() ? 0 : Look);
                else Celebrate(trail, first);
            });
        }

        string Treasure(ClueSpot spot)
        {
            foreach (var trail in session.Definition.Trails)
                if (session.Done(trail) && trail.Clues[trail.Clues.Count - 1].Spot == spot) return $"This is where we found the {Name(trail)}!";
            return null;
        }

        static string Name(ClueTrail trail) => trail.Treasure switch
        {
            "lantern" => "winged lantern",
            "shell" => "river shell",
            "bell" => "silver bell",
            _ => "treasure"
        };

        void Celebrate(ClueTrail trail, bool first)
        {
            var words = $"You found the {Name(trail)}!" + (first ? " This patch is for your backpack." :
                session.Finished ? " That was the last treasure." : "");
            note.TellThen(still() ? 0 : Look, "Treasure", words, first ? patchPicture : null, () =>
            {
                if (!Offering) return;
                Offer("There's another note in the chest. Follow it now?");
                // Read appears where Back was.
                note.Rest();
            });
        }

        void Listen()
        {
            // Hearing a clue is a fine way to follow it. The record only keeps it apart from reading.
            Try(voice.Audible ? session.Hear() : session, () =>
            {
                Reopen();
                card.ReadAloud();
            });
        }

        void Help(TreasureSession next) => Try(next, () =>
        {
            Reopen();
            card.Help(session.Clue);
        });

        // A child may have walked away before a retry could save what they asked for.
        void Reopen()
        {
            if (!card.Open) OpenCard(false, 0);
        }

        void OpenCard(bool found, float wait)
        {
            saver.Aside = false;
            card.Show(session.Clue, session.Step, session.Trail.Clues.Count, found, wait);
        }

        public void Close()
        {
            card.Hide();
            changed();
        }

        public void Allow(bool visible) => card.Allow(visible);

        void Try(TreasureSession next, Action then) => saver.Try(next == session ? null : save =>
        {
            save.Treasure = next.Record;
            return save;
        }, () => session = next, then);

        public void Refresh()
        {
            if (saver.Aside || !Following) card.Hide();
            foreach (var spot in spots)
            {
                var place = session?.Definition.FindSpot(spot.Id);
                var solved = place != null && Solved(place);
                spot.Show(solved, shown && !still());
                focus.SetVerb(spot.Id, spot.Group == "doors" ? "Knock" :
                    spot.Group == "leaves" && !solved && Following ? "Dig" : "Look");
            }
            shown = true;
            scroll.SetActive(Offering);
            focus.SetVerb(Basket, Offering || Following ? "Read" : "Look");
            patch.SetActive(session?.OwnedRewardId != null);

            var lead = Following && session.Clue.Shown;
            if (lead) ring.transform.position = Spot(session.Clue.Clue.Spot.Id).Front + Vector3.up * 0.05f;
            ring.SetActive(lead);
            // The button shares the strip with the words.
            read.gameObject.SetActive(Following);
            goalWords.sizeDelta = new Vector2(Following ? goalWidth - 160 : goalWidth, goalWords.sizeDelta.y);
            goalWords.anchoredPosition = new Vector2(Following ? -78 : 2, goalWords.anchoredPosition.y);
        }

        bool Solved(ClueSpot place)
        {
            foreach (var clue in session.Definition.Clues)
                if (clue.Spot == place && session.Solved(clue)) return true;
            return false;
        }
    }
}
