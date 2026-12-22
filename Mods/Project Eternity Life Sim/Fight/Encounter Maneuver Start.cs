using System.Collections.Generic;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// A maneuver whose cost is paid: when it counts as a move action the combatants watching its user react first, and the maneuver applies unless one of them interrupts it.
    /// </summary>
    public sealed class EncounterManeuverStart : EncounterSequence
    {
        public enum Stages { OfferReactions, ApplyManeuver }

        private readonly OverworldEncounter Encounter;
        private readonly PlayerCharacter ManeuverUser;
        private readonly EncounterManeuver Maneuver;
        private readonly PlayerCharacter Target;
        private readonly int ActivityAttackCount;
        private Stages Stage;
        private EncounterMovementReactions OpeningReactions;

        public EncounterManeuverStart(OverworldEncounter Encounter, PlayerCharacter ManeuverUser, EncounterManeuver Maneuver, PlayerCharacter Target, int ActivityAttackCount)
        {
            this.Encounter = Encounter;
            this.ManeuverUser = ManeuverUser;
            this.Maneuver = Maneuver;
            this.Target = Target;
            this.ActivityAttackCount = ActivityAttackCount;
            Stage = Stages.OfferReactions;
        }

        public override void PlayStages()
        {
            if (Stage == Stages.OfferReactions)
            {
                if (Maneuver.ProvokesMovementReactions)
                {
                    OpeningReactions = new EncounterMovementReactions(Encounter, ManeuverUser, new HashSet<PlayerCharacter>(), true, false, false, LifeSimRequirement.OpponentMovementRequirementName);
                }

                Stage = Stages.ApplyManeuver;
            }

            if (OpeningReactions != null)
            {
                OpeningReactions.PlayStages();
                if (!OpeningReactions.IsComplete)
                {
                    return;
                }

                if (OpeningReactions.MovementInterrupted)
                {
                    IsComplete = true;
                    return;
                }
            }

            ManeuverUser.Combat.ActivityAttackCount = ActivityAttackCount;
            if (Target != null && Target != ManeuverUser && !Maneuver.TargetsCorpse && Encounter.Fight.Relations.IsHostile(ManeuverUser, Target))
            {
                ConditionRules.EndOnHostileAction(Target);
                ManeuverUser.ActiveSpells.NoteHostileAction();
            }

            Maneuver.Apply(Encounter.Fight, ManeuverUser, Target, RandomHelper.Next(20) + 1);
            ManeuverUser.Combat.ActivityAttackCount = -1;
            IsComplete = true;
        }
    }
}
