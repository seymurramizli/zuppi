using System;
using UnityEngine;
using UnityEngine.UI;
using Zuppi.Rules.Learning;

namespace Zuppi.Exploration
{
    // Shows one clue in large words, with help beside it. The rules decide what counts.
    public sealed class ClueCard : MonoBehaviour
    {
        [SerializeField] GameObject panel;
        [SerializeField] Text title;
        [SerializeField] Text clue;
        [SerializeField] Text cue;
        [SerializeField] TrailButton go;
        [SerializeField] TrailButton listen;
        [SerializeField] TrailButton hint;
        [SerializeField] TrailButton showMe;
        [SerializeField] BoardVoice voice;
        [SerializeField] Image clueLight;
        [SerializeField] Image cueLight;
        [SerializeField] Image listenRing;

        // Each line under the clue, and its recording.
        static readonly (string line, string words) Read = ("clue-read", "Read the clue. To hear it, tap Listen."),
            Found = ("clue-found", "You found the next clue!"),
            Missed = ("clue-missed", "Not this one. Look at the big word."),
            Hinted = ("clue-hinted", "The big words can help you."),
            Shown = ("clue-shown", "Follow Zuppi to the gold ring.");

        // Dark enough on the paper, and larger too, so the color never stands alone.
        const string Big = "#A8480C";

        ClueSession session;
        (string line, string words) said;
        bool explained;
        bool open;
        bool allowed = true;
        float wait;

        public bool Open => open;
        public bool Ready => panel && title && clue && cue && go && listen && hint && showMe && voice && clueLight && cueLight && listenRing;

        public static string Line(Clue clue) => "clue-" + clue.Id;

        public void Bind(Action onGo, Action onListen, Action onHint, Action onShowMe)
        {
            go.onClick.AddListener(() => onGo());
            listen.onClick.AddListener(() => onListen());
            hint.onClick.AddListener(() => onHint());
            showMe.onClick.AddListener(() => onShowMe());
            Refresh();
        }

        // A wait lets the child see the door or chest open before the card covers it.
        public void Show(ClueSession current, int step, int steps, bool found, float seconds) => Begin(current, step, steps,
            current.Shown ? Shown : current.Hinted ? Hinted : found ? Found : Read, seconds);

        public void Miss(ClueSession current, int step, int steps) => Begin(current, step, steps, Missed, 0);

        void Begin(ClueSession current, int step, int steps, (string line, string words) next, float seconds)
        {
            session = current;
            title.text = $"Clue {step} of {steps}";
            said = next;
            open = true;
            wait = seconds;
            Rest();
            Render();
            Refresh();
            if (wait <= 0) Announce();
        }

        // Keeps the card open and shows what the child just asked for.
        public void Help(ClueSession current)
        {
            session = current;
            Tell(current.Shown ? Shown : Hinted);
        }

        void Tell((string line, string words) next)
        {
            said = next;
            Rest();
            Render();
            Announce();
        }

        void Announce()
        {
            // Once is enough to learn what Listen does.
            if (said == Read && explained) return;
            if (said == Read) explained = true;
            voice.Announce(said.line, Array.Empty<string>());
        }

        public void ReadAloud()
        {
            explained = true;
            voice.Say(Line(session.Clue), Array.Empty<string>());
        }

        public void Hide()
        {
            if (open) voice.Stop();
            open = false;
            wait = 0;
            Refresh();
        }

        public void Allow(bool visible)
        {
            if (allowed == visible) return;
            allowed = visible;
            if (visible && open)
            {
                Rest();
                // Settings may have changed the text size.
                Render();
            }
            Refresh();
        }

        // Buttons can appear where the last tap landed.
        void Rest()
        {
            foreach (var button in panel.GetComponentsInChildren<TrailButton>(true)) button.Rest();
        }

        void Refresh() => panel.SetActive(open && allowed && wait <= 0);

        void Render()
        {
            // Rich text has no relative size, so work it out from the size the child has chosen.
            var big = Mathf.RoundToInt(clue.fontSize * 1.2f);
            string Mark(string text, string word) =>
                System.Text.RegularExpressions.Regex.Replace(text, @"\b" + word + @"\b", $"<size={big}><color={Big}>{word}</color></size>");

            var words = session.Clue.Text;
            if (said == Missed) words = Mark(words, session.Missed);
            else if (session.Hinted)
                foreach (var word in session.Clue.Words) words = Mark(words, word);
            clue.text = words;
            cue.text = said.words;
            hint.gameObject.SetActive(!session.Hinted && !session.Shown);
            showMe.gameObject.SetActive(!session.Shown);
            listen.gameObject.SetActive(voice.Has(Line(session.Clue)));
        }

        // Pausing holds the wait too.
        void LateUpdate()
        {
            if (!open || !allowed) return;
            if (wait > 0)
            {
                wait -= Time.deltaTime;
                if (wait > 0) return;
                Refresh();
                Rest();
                Announce();
            }
            var saying = voice.Saying;
            Light(clueLight, clue, voice.Subtitles && saying == Line(session.Clue));
            Light(cueLight, cue, voice.Subtitles && saying == said.line);
            // Steady while the voice explains the button.
            var ring = saying == Read.line;
            if (listenRing.gameObject.activeSelf != ring) listenRing.gameObject.SetActive(ring);
        }

        static void Light(Image light, Text words, bool on)
        {
            if (light.gameObject.activeSelf != on) light.gameObject.SetActive(on);
            if (!on) return;
            var room = words.rectTransform.rect.size;
            light.rectTransform.sizeDelta = new Vector2(Mathf.Min(words.preferredWidth + 48, room.x),
                Mathf.Min(room.y, words.preferredHeight + 16));
        }
    }
}
