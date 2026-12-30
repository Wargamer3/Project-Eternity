using System.Collections.Generic;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The maneuvers that are part of a spell or an action, as a sweep that Trips three foes or a Shove after a hit: its user makes them one after the other, each with the
    /// multiple attack penalty there was before the first. One waits until the creature moved by the one before stands where it goes. The Stride after a creature that was
    /// Shoved is made once the spell or the action is over.
    /// </summary>
    public sealed class EncounterSpellManeuvers : EncounterSequence
    {
        public enum Stages { StartNext, WaitForContact, WaitForDisplacement }

        private readonly OverworldEncounter Encounter;
        private readonly PlayerCharacter ManeuverUser;
        private readonly List<EncounterManeuver> ListManeuver;
        private readonly List<PlayerCharacter> ListTarget;
        // How many attacks its user had made before the first maneuver, none outside its own turn.
        private int AttackCount;
        // A success of the maneuvers is a critical one.
        private readonly bool ImprovesSuccess;
        // The maneuvers don't count for the multiple attack penalty.
        private readonly bool SparesPenalty;
        // The spell that keeps the degree of each maneuver for what follows it. Null when nothing does.
        private readonly ActiveSpell ResultSpell;
        private int Natural;
        private int NextManeuverIndex;
        private int NextTargetIndex;
        private Stages Stage;
        private StrikeContact Contact;

        public EncounterSpellManeuvers(OverworldEncounter Encounter, PlayerCharacter ManeuverUser, List<EncounterManeuver> ListManeuver, List<PlayerCharacter> ListTarget, int Natural,
            bool ImprovesSuccess, bool SparesPenalty, ActiveSpell ResultSpell)
        {
            this.ImprovesSuccess = ImprovesSuccess;
            this.SparesPenalty = SparesPenalty;
            this.ResultSpell = ResultSpell;
            this.Encounter = Encounter;
            this.ManeuverUser = ManeuverUser;
            this.ListManeuver = new List<EncounterManeuver>(ListManeuver);
            this.ListTarget = new List<PlayerCharacter>(ListTarget);
            this.Natural = Natural;
            if (Encounter.Fight.Acting == ManeuverUser)
            {
                AttackCount = ManeuverUser.Combat.ManeuverAttackCount;
            }

            Stage = Stages.StartNext;
        }

        // The maneuvers don't have the multiple attack penalty.
        public void IgnoreEarlierAttacks()
        {
            AttackCount = 0;
        }

        public override void PlayStages()
        {
            while (!IsComplete)
            {
                if (Stage == Stages.StartNext)
                {
                    StartNext();
                }
                else if (Stage == Stages.WaitForContact)
                {
                    if (!Contact.IsReached())
                    {
                        return;
                    }

                    MakeNext();
                    Stage = Stages.WaitForDisplacement;
                }
                else
                {
                    if (Encounter.HasPendingDisplacement() || Encounter.IsBeingMoved(ListTarget[NextTargetIndex]))
                    {
                        return;
                    }

                    GoToNextTarget();
                    Stage = Stages.StartNext;
                }
            }
        }

        private void StartNext()
        {
            if (NextManeuverIndex >= ListManeuver.Count)
            {
                IsComplete = true;
            }
            else if (CanMakeNext())
            {
                Contact = Encounter.StartManeuverMotion(ManeuverUser, ListManeuver[NextManeuverIndex].ManeuverName, ListTarget[NextTargetIndex]);
                Stage = Stages.WaitForContact;
            }
            else
            {
                GoToNextTarget();
            }
        }

        private bool CanMakeNext()
        {
            if (NextTargetIndex >= ListTarget.Count)
            {
                return false;
            }

            EncounterManeuver NextManeuver = ListManeuver[NextManeuverIndex];
            PlayerCharacter NextTarget = ListTarget[NextTargetIndex];
            return ManeuverUser.CurrentHP > 0 && NextTarget.CurrentHP > 0 && NextManeuver.CanUse(ManeuverUser) && NextManeuver.CanTarget(Encounter.Fight, ManeuverUser, NextTarget);
        }

        private void MakeNext()
        {
            EncounterManeuver NextManeuver = ListManeuver[NextManeuverIndex];
            PlayerCharacter NextTarget = ListTarget[NextTargetIndex];
            int PreviousActivityCount = ManeuverUser.Combat.ActivityAttackCount;
            int PreviousStrikeCount = ManeuverUser.Combat.StrikesThisTurn;
            ManeuverUser.Combat.ActivityAttackCount = AttackCount;
            ManeuverUser.Combat.ImprovesCheckSuccess = ImprovesSuccess;
            NextManeuver.Apply(Encounter.Fight, ManeuverUser, NextTarget, Natural);
            ManeuverUser.Combat.ImprovesCheckSuccess = false;
            if (SparesPenalty)
            {
                ManeuverUser.Combat.StrikesThisTurn = PreviousStrikeCount;
            }

            if (ResultSpell != null)
            {
                ResultSpell.RememberSaveDegree(NextTarget, ManeuverUser.Combat.LastCheckDegree);
            }

            ManeuverUser.Combat.ActivityAttackCount = PreviousActivityCount;
            Encounter.FollowManeuverResult(ManeuverUser, NextManeuver.ManeuverName, NextTarget);
            Natural = RandomHelper.Next(20) + 1;
        }

        // The targets of a maneuver in their order, then those of the next maneuver.
        private void GoToNextTarget()
        {
            NextTargetIndex++;
            if (NextTargetIndex >= ListTarget.Count)
            {
                NextTargetIndex = 0;
                NextManeuverIndex++;
            }
        }
    }
}
