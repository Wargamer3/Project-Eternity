using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The actions a being takes as it arrives, or as it departs, one after the other. The spell user says where those that point somewhere go (SpaceChoice), and leaves it to
    /// the being when it declines; the being picks the targets of the others by itself.
    /// </summary>
    public sealed class EncounterIncarnateActions : EncounterSequence
    {
        private readonly Skirmish Fight;
        private readonly ActiveSpell CallingSpell;
        private readonly List<string> ListActionPath;
        // The creature the actions start from: the being, or the spell user it came back to.
        private readonly PlayerCharacter Starter;
        private readonly List<PlayerCharacter> ListReachedCreature;
        private int NextActionIndex;
        private IncarnateAction ActiveAction;
        private SpaceChoice PointChoice;
        // The run of the being along the line of its action. Null when it doesn't run.
        private EncounterGrantedMoves Run;
        private Vector3 RunStart;
        private readonly bool RunsAlongLines;
        private EncounterSpellCast ActionCast;

        public EncounterIncarnateActions(Skirmish Fight, ActiveSpell CallingSpell, List<string> ListActionPath, PlayerCharacter Starter, bool RunsAlongLines)
        {
            this.RunsAlongLines = RunsAlongLines;
            this.Fight = Fight;
            this.CallingSpell = CallingSpell;
            this.ListActionPath = ListActionPath;
            this.Starter = Starter;
            ListReachedCreature = new List<PlayerCharacter>();
        }

        public override void PlayStages()
        {
            LifeSimSpellCasts SpellCasts = LifeSimCharacterParams.GlobalParams.SpellCasts;
            SpellCasts.BeginNestedCast();
            PlayActions();
            SpellCasts.EndNestedCast();
        }

        private void PlayActions()
        {
            while (true)
            {
                if (ActionCast != null && !ActionCast.IsComplete)
                {
                    return;
                }

                ActionCast = null;
                if (ActiveAction == null)
                {
                    if (NextActionIndex == ListActionPath.Count || CallingSpell.SpellUser.CurrentHP <= 0 || Fight.IsComplete)
                    {
                        IsComplete = true;
                        return;
                    }

                    ActiveAction = CreateAction(ListActionPath[NextActionIndex]);
                    NextActionIndex++;
                }

                if (!PointAction() || !RunAlongLine())
                {
                    return;
                }

                ActionCast = ActiveAction.Take(Starter);
                ActiveAction = null;
            }
        }

        private IncarnateAction CreateAction(string ActionPath)
        {
            CastableSpell BeingAction = new CastableSpell(CallingSpell.SpellUser, new Spell(ActionPath), CallingSpell.Choice, null, CallingSpell.CastRank, false);
            if (Starter != CallingSpell.SpellUser)
            {
                BeingAction = BeingAction.CreateFromBeing(Starter);
            }

            BeingAction.FollowedSpell = CallingSpell;
            return new IncarnateAction(Fight, BeingAction, ListReachedCreature);
        }

        // The being runs to where its line ends, and those it ran over take the action. False while it runs.
        private bool RunAlongLine()
        {
            if (!RunsAlongLines || !ActiveAction.HasPoint())
            {
                return true;
            }

            OverworldEncounter Encounter = CallingSpell.SpellUser.Combat.CombatEncounter;
            if (Run == null)
            {
                CallingSpell.Being.TakePhysicalBody();
                RunStart = CombatFrame.PositionSeenBy(CallingSpell.SpellUser, Starter);
                Vector3 RunEnd = CombatFrame.PointForCreature(Starter, ActiveAction.GetFirstPoint(), CombatFrame.FrameOf(CallingSpell.SpellUser));
                GrantedMoveRules RunRules = CallingSpell.Being.CreateRunRules(ActiveAction.GetReachFeet());
                List<GrantedMove> ListRun = new List<GrantedMove>();
                ListRun.Add(new GrantedMove(Starter, CallingSpell, null, null, null, null, RunRules));
                Run = new EncounterGrantedMoves(Encounter, ListRun);
                Run.PlayStages();
                if (!Encounter.GrantedMoves.Choose(Starter, RunRules.AllowedMoves, RunEnd))
                {
                    Encounter.GrantedMoves.Decline(Starter);
                }
            }

            Run.PlayStages();
            if (!Run.IsComplete)
            {
                return false;
            }

            Run = null;
            if (Vector3.Distance(RunStart, CombatFrame.PositionSeenBy(CallingSpell.SpellUser, Starter)) > PracticeMath.ToUnits(5f))
            {
                ActiveAction.PointBack(RunStart);
            }

            return true;
        }

        // Points each area of the action. False while the spell user chooses.
        private bool PointAction()
        {
            Vector3 BeingPosition = CombatFrame.PositionSeenBy(CallingSpell.SpellUser, Starter);
            while (ActiveAction.NeedsPoint())
            {
                if (PointChoice == null)
                {
                    string Prompt = "Choose where " + ActiveAction.GetName() + " goes.";
                    PointChoice = Fight.AskSpace(new SpaceChoice(CallingSpell.SpellUser, Prompt, BeingPosition, ActiveAction.GetReachFeet(), ActiveAction));
                }

                if (!PointChoice.Answered)
                {
                    return false;
                }

                bool HasPoint = PointChoice.HasDestination;
                Vector3 Point = PointChoice.Destination;
                PointChoice = null;
                if (!HasPoint && !ActiveAction.FindAIPoint(BeingPosition, out Point))
                {
                    return true;
                }

                ActiveAction.AddPoint(Point);
            }

            return true;
        }
    }
}
