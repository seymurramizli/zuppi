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

        EqualGroupsDefinition definition;
        ForestJournal journal;
        BridgeSession session;
        BridgeSession pending;
        Action afterPending;
        // A change saved while the app was paused, shown when the child returns.
        Action saved;
        Action changed;
        Action built;
        Action uncovered;
        Func<bool> still;
        // The board steps aside when a child walks away from an unsaved change.
        bool aside;
        // Seconds to look at the uncovered planks before the message covers them.
        const float PlanksAlone = 1;

        public bool Busy => note.Open || board.Open;
        public bool Completed => session.Mission.Completed;
        public ForestJournal Journal => journal;
        public bool Ready => focus && note && note.Ready && board && board.Ready && deck && deck.Ready &&
            cover && patch && goal && goalText && retry;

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
            retry.onClick.AddListener(Retry);
            deck.Clear();
            journal = new ForestJournal(Valid, save => BridgeSession.Supports(save.Bridge));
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
        bool Valid(GameSnapshot save) => definition == null || BridgeSession.TryResume(definition, save.Bridge, out _);

        void Restore()
        {
            if (definition == null || !BridgeSession.TryResume(definition, journal.Current.Bridge, out session))
                session = new BridgeSession();
            aside = true;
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
                aside = false;
                Refresh();
            }, "Explore", () => Try(session.LeaveBoard()));
            changed();
        }

        public void Visit(string place)
        {
            if (pending != null)
            {
                Trouble();
                return;
            }
            switch (place)
            {
                case "keeper": Talk(); break;
                case "planks": Uncover(); break;
                case "board": Plan(); break;
            }
            changed();
        }

        void Talk()
        {
            if (definition == null) note.Tell(Keeper, "The plan isn't ready yet.");
            else if (Completed) note.Tell(Keeper, "We can cross again! Thank you.", showPicture: true);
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
                aside = false;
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

        // Save first. The forest changes only when the new state is safe.
        void Try(BridgeSession next, Action then = null)
        {
            if (pending != null)
            {
                Trouble();
                return;
            }
            if (next != session)
            {
                if (!Store(next))
                {
                    pending = next;
                    afterPending = then;
                    Trouble();
                    return;
                }
            }
            Refresh();
            then?.Invoke();
            changed();
        }

        bool Store(BridgeSession next)
        {
            var save = journal.Current;
            save.Bridge = next.Record;
            if (!journal.Commit(save)) return false;
            session = next;
            return true;
        }

        void Trouble()
        {
            note.Ask("Zuppi", "We couldn't save yet.", "Retry", Retry, "Explore", () =>
            {
                aside = true;
                Refresh();
            });
            Refresh();
            changed();
        }

        void Retry()
        {
            // Trying again cannot help once another adventure is there. Open that one.
            if (journal.Replaced)
            {
                SceneManager.LoadScene(gameObject.scene.buildIndex);
                return;
            }
            if (pending == null)
            {
                journal.Retry();
                Refresh();
                changed();
                return;
            }
            var next = pending;
            var then = afterPending;
            pending = null;
            afterPending = null;
            aside = false;
            Try(next, then);
        }

        // Pausing may be the last chance to save. What the change shows waits for the child to return.
        public void Flush()
        {
            if (pending == null)
            {
                if (journal.Unsaved) journal.Retry();
                return;
            }
            if (!Store(pending)) return;
            saved = afterPending ?? (() => { });
            pending = null;
            afterPending = null;
        }

        public void Return()
        {
            if (saved == null) return;
            var then = saved;
            saved = null;
            // Only the message about saving can be open here, and it no longer applies.
            if (note.Open) note.Clear();
            Refresh();
            then();
            changed();
        }

        public void Dismiss()
        {
            if (note.Open) note.Dismiss();
            else if (board.Open) Leave();
        }

        // Pause covers messages and the board without closing them.
        public void Allow(bool visible, bool exploring)
        {
            note.Allow(visible);
            board.Allow(visible && !note.Open);
            retry.gameObject.SetActive(visible && exploring && !Busy && (journal.Unsaved || pending != null));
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
            _ => ""
        };

        void Refresh()
        {
            var mission = session.Mission;
            cover.SetActive(!mission.FoundStack);
            patch.SetActive(mission.OwnedRewardId != null);
            goalText.text = Goal();
            goal.SetActive(goalText.text != "");
            focus.SetVerb("keeper", "Talk");
            focus.SetVerb("planks", mission.FoundStack ? "Look" : "Uncover");
            focus.SetVerb("board", !mission.CanPlan ? "Look" : session.Activity == null ? "Plan" :
                session.Activity.Resolved ? "Build" : "Continue");
            if (mission.Completed)
                deck.Build(session.Activity.Plan.Groups, session.Activity.Plan.PerGroup, board.Open && !still());
            if (session.View == BridgeView.Board && !aside) board.Show(session.Activity);
            else board.Hide();
        }
    }
}
