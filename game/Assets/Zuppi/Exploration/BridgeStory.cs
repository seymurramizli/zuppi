using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Zuppi.Rules;
using Zuppi.Rules.Adventure;
using Zuppi.Rules.Learning;
using Zuppi.Saves;

namespace Zuppi.Exploration
{
    // Turns visits to the keeper, stack and board into mission rules, and shows only what has been saved.
    public sealed class BridgeStory : MonoBehaviour
    {
        const string Keeper = "River keeper", Planks = "Covered planks", Board = "Work board";

        [SerializeField] TextAsset content;
        [SerializeField] ForestFocus focus;
        [SerializeField] NotePanel note;
        [SerializeField] PlanBoard board;
        [SerializeField] BridgeDeck deck;
        [SerializeField] GameObject cover;
        [SerializeField] GameObject patch;
        [SerializeField] GameObject goal;
        [SerializeField] Text goalText;
        [SerializeField] TrailButton retry;
        // What the child can do on the other side.
        [SerializeField] TreasureStory treasure;

        EqualGroupsDefinition definition;
        ForestJournal journal;
        BridgeSession session;
        StorySaver saver;
        Action changed;
        Action built;
        Action uncovered;
        Func<bool> still;
        // Seconds to look at the uncovered planks before the message covers them.
        const float PlanksAlone = 1;

        public bool Busy => note.Open || board.Open || treasure.Open;
        public bool Completed => session.Mission.Completed;
        public ForestJournal Journal => journal;
        // Where Zuppi looks while leading the way.
        public Vector3? Pointing => treasure.Pointing;
        public bool Ready => focus && note && note.Ready && board && board.Ready && deck && deck.Ready &&
            cover && patch && goal && goalText && retry && treasure && treasure.Ready;

        public void Bind(Action onChanged, Action onUncovered, Action onBuilt, Func<bool> reducedEffects)
        {
            changed = onChanged;
            uncovered = onUncovered;
            built = onBuilt;
            still = reducedEffects;
            if (!ReadPlan(out var problem)) Debug.LogError("The bridge plan could not be read. " + problem, this);

            note.Bind(onChanged);
            board.Bind(id => Try(session.ChoosePlan(id)), choice => Try(session.Select(choice)),
                () => Try(session.Check()), () => Try(session.Hint()), () => Try(session.ShowMe()),
                Leave, Build);
            retry.onClick.AddListener(() => saver.Retry());
            deck.Clear();
            journal = new ForestJournal(Valid, save => BridgeSession.Supports(save.Bridge) && TreasureSession.Supports(save.Treasure));
            saver = new StorySaver(journal, note, gameObject.scene.path, Refresh, changed);
            treasure.Bind(saver, uncovered, still, changed);
            if (definition == null) journal.Protect();
            Restore();
        }

        bool ReadPlan(out string problem)
        {
            problem = content ? null : "The file is missing.";
            if (!content) return false;
            try
            {
                var plan = EqualGroupsDefinition.Parse(content.text);
                if (!BridgeSession.Supports(plan)) throw new FormatException("It is for another version of the game.");
                definition = plan;
                return true;
            }
            catch (FormatException error)
            {
                problem = error.Message;
                return false;
            }
        }

        // Without its plan the game still opens, and leaves the saved mission as it was.
        bool Valid(GameSnapshot save) => (definition == null || BridgeSession.TryResume(definition, save.Bridge, out _)) &&
            // Nobody reaches the note before there is a bridge.
            (!save.Treasure.FoundNote || save.Bridge.Completed) && treasure.Valid(save.Treasure);

        void Restore()
        {
            if (definition == null || !BridgeSession.TryResume(definition, journal.Current.Bridge, out session))
                session = new BridgeSession();
            treasure.Restore(journal.Current.Treasure);
            saver.Aside = true;
            Refresh();
            if (journal.Status == LoadStatus.Unreadable)
                note.Ask("Zuppi", "We can't open your adventure yet. Please ask a grown-up.", "Try again",
                    () => SceneManager.LoadScene(gameObject.scene.buildIndex), null, null);
            else if (journal.Status == LoadStatus.Recovered)
                note.Tell("Zuppi", "We went back to your last safe spot.");
            changed();
        }

        // Called once the child leaves the picker.
        public void Begin()
        {
            if (session.View != BridgeView.Board) return;
            note.Ask(Board, "Your bridge plan is waiting.", "Continue", () =>
            {
                saver.Aside = false;
                Refresh();
            }, "Explore", () => Try(session.LeaveBoard()));
            changed();
        }

        public void Visit(string place)
        {
            if (saver.Waiting)
            {
                saver.Trouble();
                return;
            }
            switch (place)
            {
                case "keeper": Talk(); break;
                case "planks": Uncover(); break;
                case "board": Plan(); break;
                default: treasure.Visit(place); break;
            }
            changed();
        }

        void Talk()
        {
            if (definition == null) note.Tell(Keeper, "The plan isn't ready yet.");
            else if (Completed) note.Tell(Keeper, treasure.Advice, showPicture: true);
            else if (!session.Mission.Accepted)
            {
                session = session.Talk();
                note.Ask(Keeper, "The bridge needs new planks. Can you help?",
                    "Help", () => Try(session.Accept(), () => note.Tell(Keeper, Goal() + " Thank you!")),
                    "Later", () => session = session.Later());
            }
            else note.Tell(Keeper, Goal());
        }

        void Uncover()
        {
            if (session.Mission.FoundStack)
                note.Tell(Planks, Completed ? "These planks can stay dry for another day." : Found());
            else if (definition == null) note.Tell(Planks, "The cloth keeps the wood dry when it rains.");
            else Try(session.Uncover(), () =>
            {
                uncovered();
                note.TellAfter(PlanksAlone, Planks, Found());
            });
        }

        string Found() => session.Mission.Accepted
            ? "The planks are ready. Now plan the bridge." : "The keeper might need these.";

        void Plan()
        {
            if (definition == null) note.Ask(Board, "The plan isn't ready yet.", "Try again", FindPlan, "Explore", null);
            else if (Completed) note.Tell(Board, PlanBoard.Describe(session.Activity.Plan) + ". " + PlanBoard.Equation(session.Activity.Plan));
            else if (session.Mission.CanPlan)
            {
                saver.Aside = false;
                if (session.View == BridgeView.Board) Refresh();
                else Try(session.OpenBoard(definition));
            }
            else note.Tell(Board, "The planks by the ferns have the same ties.");
        }

        void FindPlan()
        {
            if (ReadPlan(out _)) SceneManager.LoadScene(gameObject.scene.buildIndex);
            else Plan();
        }

        void Leave() => Try(session.LeaveBoard());

        void Build() => Try(session.Build(), () =>
        {
            note.Tell(Keeper, "We can cross again! This patch is for your backpack.", showPicture: true);
            built();
        });

        void Try(BridgeSession next, Action then = null) => saver.Try(next == session ? null : save =>
        {
            save.Bridge = next.Record;
            return save;
        }, () => session = next, then);

        public void Flush() => saver.Flush();
        public void Return() => saver.Return();

        public void Dismiss()
        {
            if (note.Open) note.Dismiss();
            else if (board.Open) Leave();
            else treasure.Close();
        }

        // Pause covers messages and the board without closing them.
        public void Allow(bool visible, bool exploring)
        {
            note.Allow(visible);
            board.Allow(visible && !note.Open);
            treasure.Allow(visible && !note.Open);
            retry.gameObject.SetActive(visible && exploring && !Busy && saver.Unsaved);
        }

        public void Keep(Func<GameSnapshot, GameSnapshot> change)
        {
            journal.Keep(change(journal.Current));
            changed();
        }

        string Goal() => session.Objective switch
        {
            BridgeObjective.FindStack => "Find the planks by the ferns.",
            BridgeObjective.Plan => "Plan the bridge at the work board.",
            BridgeObjective.Build => "Build the bridge at the work board.",
            _ => Completed ? treasure.Goal : ""
        };

        void Refresh()
        {
            var mission = session.Mission;
            cover.SetActive(!mission.FoundStack);
            patch.SetActive(mission.OwnedRewardId != null);
            goalText.text = Goal();
            goal.SetActive(goalText.text != "");
            treasure.Refresh();
            focus.SetVerb("keeper", "Talk");
            focus.SetVerb("planks", mission.FoundStack ? "Look" : "Uncover");
            focus.SetVerb("board", !mission.CanPlan ? "Look" : session.Activity == null ? "Plan" :
                session.Activity.Resolved ? "Build" : "Continue");
            if (mission.Completed)
                deck.Build(session.Activity.Plan.Groups, session.Activity.Plan.PerGroup, board.Open && !still());
            if (session.View == BridgeView.Board && !saver.Aside) board.Show(session.Activity);
            else board.Hide();
        }
    }
}
