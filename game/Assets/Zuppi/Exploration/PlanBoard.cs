using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Zuppi.Rules.Learning;

namespace Zuppi.Exploration
{
    // Shows the current plan and reports taps. All scoring stays in the learning rules.
    public sealed class PlanBoard : MonoBehaviour
    {
        enum Face { Closed, Choosing, Solving, Solved }

        [Serializable]
        class PlanChoice
        {
            public TrailButton button;
            public BundlePicture picture;
            public Text caption;

            public bool Ready => button && picture && picture.Ready && caption;
        }

        [Serializable]
        class Answer
        {
            public TrailButton button;
            public Text label;

            public bool Ready => label && ChoiceRow.Valid(button);
        }

        [SerializeField] GameObject panel;
        [SerializeField] Text question;
        [SerializeField] Text cue;
        [SerializeField] BundlePicture bundles;
        [SerializeField] PlanChoice[] plans;
        [SerializeField] Answer[] answers;
        [SerializeField] TrailButton leave;
        [SerializeField] TrailButton change;
        [SerializeField] TrailButton hint;
        [SerializeField] TrailButton showMe;
        [SerializeField] TrailButton check;
        [SerializeField] TrailButton build;
        [SerializeField] TrailButton listen;
        [SerializeField] BoardVoice voice;
        // Bands of light behind the question and the cue.
        [SerializeField] Image questionLight;
        [SerializeField] Image cueLight;
        // Around the three answers, Hint, Show me, Check and Build, in that order.
        [SerializeField] Image[] rings;

        static readonly string[] Words =
        {
            "zero", "one", "two", "three", "four", "five", "six",
            "seven", "eight", "nine", "ten", "eleven", "twelve"
        };

        // What each button is for, said once for a child who cannot read its label.
        static readonly (string line, string words)[] Prompts =
        {
            ("tap-number", "Tap a number."),
            ("tap-hint", "For a clue, tap Hint."),
            ("tap-show-me", "To see the answer, tap Show me."),
            ("tap-check", "Tap Check to see if you're right."),
            ("tap-build", "Tap Build to fix the bridge.")
        };

        const int Number = 0, Clue = 1, Demonstration = 2, Checking = 3, Building = 4;

        // Prompts this child has heard, or no longer needs because they used the button.
        readonly HashSet<string> known = new();
        // The board's own words, and the prompt written over them while it is spoken.
        string written;
        string prompted;
        bool chosen;
        EqualGroupsSession session;
        // Names the spoken version of the words on the board.
        string line;
        bool changing;
        Face face;
        bool open;
        bool allowed = true;

        public bool Open => open;
        public bool Ready => panel && question && cue && bundles && bundles.Ready &&
            plans != null && plans.Length == 2 && Array.TrueForAll(plans, item => item != null && item.Ready) &&
            answers != null && answers.Length == 3 && Array.TrueForAll(answers, item => item != null && item.Ready) &&
            leave && change && hint && showMe && check && build && listen && voice && questionLight && cueLight &&
            rings != null && rings.Length == 7 && Array.TrueForAll(rings, ring => ring);

        public void Bind(Action<string> choosePlan, Action<int> select, Action onCheck, Action onHint,
            Action onShowMe, Action onLeave, Action onBuild)
        {
            for (var i = 0; i < plans.Length; i++)
            {
                var index = i;
                plans[i].button.onClick.AddListener(() =>
                {
                    changing = false;
                    choosePlan(session.Definition.Plans[index].Id);
                });
            }
            for (var i = 0; i < answers.Length; i++)
            {
                var index = i;
                answers[i].button.onClick.AddListener(() =>
                {
                    Knows(Number);
                    select(session.Plan.Choices[index]);
                });
            }
            check.onClick.AddListener(() =>
            {
                Knows(Checking);
                onCheck();
            });
            hint.onClick.AddListener(() =>
            {
                Knows(Clue);
                onHint();
            });
            showMe.onClick.AddListener(() =>
            {
                Knows(Demonstration);
                onShowMe();
            });
            leave.onClick.AddListener(() => onLeave());
            build.onClick.AddListener(() => onBuild());
            listen.onClick.AddListener(() => voice.Say(line, Next(true)));
            change.onClick.AddListener(() =>
            {
                changing = true;
                Render();
            });
            Refresh();
        }

        public void Show(EqualGroupsSession activity)
        {
            if (!open) changing = false;
            session = activity;
            open = true;
            Refresh();
            Render();
        }

        public void Hide()
        {
            // A closed board must not cut off words from somewhere else.
            if (open) voice.Stop();
            open = false;
            face = Face.Closed;
            // Coming back to the board reads its words again.
            line = null;
            Refresh();
        }

        public void Allow(bool visible)
        {
            var returned = visible && !allowed;
            if (returned) Rest();
            allowed = visible;
            // Settings may have turned subtitles on or off.
            if (returned && open) Render();
            Refresh();
        }

        void Turn(Face next)
        {
            if (face == next) return;
            face = next;
            Rest();
        }

        // Buttons can appear where the last tap landed.
        void Rest()
        {
            foreach (var button in panel.GetComponentsInChildren<TrailButton>(true)) button.Rest();
        }

        void Refresh() => panel.SetActive(open && allowed);

        void Knows(int prompt) => known.Add(Prompts[prompt].line);

        // The buttons worth explaining now. Listen explains them again.
        List<string> Next(bool again)
        {
            var next = new List<string>();
            void Add(int prompt)
            {
                if (again || !known.Contains(Prompts[prompt].line)) next.Add(Prompts[prompt].line);
            }

            if (session.Plan == null || changing && session.CanChangePlan) return next;
            if (session.Resolved) Add(Building);
            else if (session.CanCheck) Add(Checking);
            // A hint stands alone, so nothing covers its sum.
            else if (session.Record.Feedback != Cue.OutlineOneGroup && session.Record.Feedback != Cue.RepeatedAddition)
            {
                Add(Number);
                Add(Clue);
                Add(Demonstration);
            }
            return next;
        }

        // With subtitles, the words light up while they are spoken. A button's ring needs no subtitles.
        void LateUpdate()
        {
            if (session == null) return;
            var saying = open && allowed ? voice.Saying : null;
            var spoken = voice.Subtitles && line != null && saying == line;
            var prompt = Array.FindIndex(Prompts, item => item.line == saying);
            if (prompt >= 0) Knows(prompt);
            // Between two prompts the first one stays, so the words do not flicker.
            if (prompt >= 0) prompted = Prompts[prompt].words;
            else if (saying != null || !voice.More) prompted = null;
            var written = voice.Subtitles && prompted != null ? prompted : this.written;
            if (cue.text != written) cue.text = written;
            Light(questionLight, question, spoken && (line == "choose-plan" || line == "count"));
            Light(cueLight, cue, spoken && line != "choose-plan" || voice.Subtitles && prompt >= 0);
            for (var i = 0; i < rings.Length; i++) Ring(rings[i], prompt >= 0 && prompt == Mathf.Max(Number, i - 2));
        }

        // Eases in and out, so nothing flashes.
        static void Ring(Image ring, bool on)
        {
            var color = ring.color;
            color.a = Mathf.MoveTowards(color.a, on ? 1 : 0, Time.deltaTime * 4);
            ring.color = color;
            var visible = on || color.a > 0;
            if (ring.gameObject.activeSelf != visible) ring.gameObject.SetActive(visible);
        }

        static void Light(Image light, Text words, bool on)
        {
            if (light.gameObject.activeSelf != on) light.gameObject.SetActive(on);
            if (!on) return;
            var room = words.rectTransform.rect.size;
            light.rectTransform.sizeDelta = new Vector2(Mathf.Min(words.preferredWidth + 48, room.x), Mathf.Min(room.y, 70));
        }

        void Render()
        {
            var plan = session.Plan;
            var choosing = plan == null || changing && session.CanChangePlan;
            var solving = !choosing && !session.Resolved;
            Turn(choosing ? Face.Choosing : solving ? Face.Solving : Face.Solved);
            for (var i = 0; i < plans.Length; i++)
            {
                plans[i].button.gameObject.SetActive(choosing);
                if (!choosing) continue;
                var option = session.Definition.Plans[i];
                plans[i].picture.Draw(option.Groups, option.PerGroup);
                plans[i].caption.text = Describe(option);
            }
            bundles.gameObject.SetActive(!choosing);
            cue.gameObject.SetActive(!choosing);
            change.gameObject.SetActive(solving && session.CanChangePlan);
            hint.gameObject.SetActive(solving);
            showMe.gameObject.SetActive(solving);
            check.gameObject.SetActive(solving);
            check.interactable = session.CanCheck;
            build.gameObject.SetActive(!choosing && session.Resolved);
            for (var i = 0; i < answers.Length; i++)
            {
                answers[i].button.gameObject.SetActive(solving);
                if (!solving) continue;
                answers[i].label.text = plan.Choices[i].ToString();
                ChoiceRow.Mark(answers[i].button, session.Record.Selection == plan.Choices[i]);
            }

            var words = Spoken(plan, choosing);
            if (words != line)
            {
                voice.Stop();
                line = words;
                chosen = session.CanCheck;
                voice.Announce(line, Next(false));
            }
            else if (chosen != session.CanCheck)
            {
                chosen = session.CanCheck;
                voice.Follow(Next(false));
            }
            listen.gameObject.SetActive(voice.Has(line));

            if (choosing)
            {
                question.text = "Pick a plan for the bridge";
                return;
            }
            bundles.Draw(plan.Groups, plan.PerGroup);
            question.text = session.Resolved ? Equation(plan) : "How many planks are there altogether?";
            written = session.Resolved ? Explain(plan) : Prompt(session.Record.Feedback, plan);
            // Every other line is already written on the board, word for word.
            if (!session.Resolved && session.Record.Feedback == Cue.RepeatedAddition && voice.Subtitles && voice.Has(line))
                written += "    What's " + Repeat(plan, Words[plan.PerGroup], " plus ") + "?";
            prompted = null;
            cue.text = written;
            bundles.Outline(Marked(session.Resolved ? Cue.None : session.Record.Feedback));
        }

        // Listening is never counted as a hint. It repeats what is already written.
        string Spoken(EqualGroupsPlan plan, bool choosing) => choosing ? "choose-plan" :
            session.Resolved ? "answer-" + plan.Id : session.Record.Feedback switch
            {
                Cue.OutlineOneGroup => "one-bundle-" + plan.Id,
                Cue.RepeatedAddition => "add-" + plan.Id,
                Cue.SingleGroup => "other-bundles",
                Cue.Sum => "same-number",
                _ => "count"
            };

        static Predicate<int> Marked(Cue cue) => cue switch
        {
            Cue.OutlineOneGroup => group => group == 0,
            Cue.SingleGroup => group => group > 0,
            Cue.Sum => _ => true,
            Cue.RepeatedAddition => _ => true,
            _ => null
        };

        static string Prompt(Cue cue, EqualGroupsPlan plan) => cue switch
        {
            Cue.OutlineOneGroup => $"This bundle has {Words[plan.PerGroup]} planks.",
            Cue.RepeatedAddition => Repeat(plan, plan.PerGroup.ToString(), " + ") + " = ?",
            Cue.SingleGroup => "Keep counting from one bundle to the next.",
            Cue.Sum => "Point to each plank as you count.",
            _ => "Count all the planks."
        };

        public static string Describe(EqualGroupsPlan plan) => $"{plan.Groups} bundles of {plan.PerGroup}";
        public static string Equation(EqualGroupsPlan plan) =>
            Repeat(plan, plan.PerGroup.ToString(), " + ") + " = " + plan.Total;

        static string Explain(EqualGroupsPlan plan)
        {
            var sentence = Repeat(plan, Words[plan.PerGroup], " and ") + " make " + Words[plan.Total] + ".";
            return char.ToUpperInvariant(sentence[0]) + sentence.Substring(1);
        }

        static string Repeat(EqualGroupsPlan plan, string part, string joint)
        {
            var parts = new string[plan.Groups];
            Array.Fill(parts, part);
            return string.Join(joint, parts);
        }
    }
}
