using System.Collections.Generic;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// A maneuver whose cost is paid and that its start didn't waste: the combatants watching its user react when it is a move action or a manipulate action, then its user
    /// makes the motion of it unless one of them interrupts it, and the maneuver applies when that motion reaches its target.
    /// </summary>
    public sealed class EncounterManeuverStart : EncounterSequence
    {
        public enum Stages { OfferReactions, StartMotion, WaitForContact, ApplyManeuver }

        private readonly OverworldEncounter Encounter;
        private readonly PlayerCharacter ManeuverUser;
        private readonly EncounterManeuver Maneuver;
        // What the combatants watching its user answer. Null for a maneuver that casts a spell.
        private readonly CreatureAction StartedAction;
        private readonly PlayerCharacter Target;
        private readonly int ActivityAttackCount;
        // False for a maneuver that casts a spell: those who watch its user react to the cast (EncounterSpellCast).
        private readonly bool IsManipulateAction;
        private Stages Stage;
        private EncounterWatcherReactions OpeningReactions;
        private StrikeContact Contact;
        private readonly string ManeuverName;
        // How far the target stood as the motion started.
        private float StartingDistance;

        public EncounterManeuverStart(OverworldEncounter Encounter, PlayerCharacter ManeuverUser, CharacterCapability Capability, EncounterManeuver Maneuver, PlayerCharacter Target,
            int ActivityAttackCount, CreatureAction StartedAction)
        {
            this.Encounter = Encounter;
            this.ManeuverUser = ManeuverUser;
            this.Maneuver = Maneuver;
            ManeuverName = Capability.Name;
            this.Target = Target;
            this.ActivityAttackCount = ActivityAttackCount;
            this.StartedAction = StartedAction;
            Stage = Stages.OfferReactions;
            IsManipulateAction = !Maneuver.CastsSpell && SaveEffect.HasTraitName(Capability.ListTraitsRelativePath, "Manipulate");
        }

        public override void PlayStages()
        {
            if (Stage == Stages.OfferReactions)
            {
                if (Maneuver.ProvokesMovementReactions)
                {
                    OpeningReactions = new EncounterWatcherReactions(Encounter, ManeuverUser, new HashSet<PlayerCharacter>(), true, false, false, LifeSimRequirement.OpponentMovementRequirementName);
                    OpeningReactions.WatchedAction = StartedAction;
                }
                else if (IsManipulateAction)
                {
                    OpeningReactions = new EncounterWatcherReactions(Encounter, ManeuverUser, EncounterWatcherReactions.Openings.ManipulateAction);
                    OpeningReactions.WatchedAction = StartedAction;
                }
                else if (StartedAction != null)
                {
                    OpeningReactions = new EncounterWatcherReactions(Encounter, StartedAction);
                }

                Stage = Stages.StartMotion;
            }

            if (Stage == Stages.StartMotion && OpeningReactions != null)
            {
                OpeningReactions.PlayStages();
                if (!OpeningReactions.IsComplete)
                {
                    return;
                }

                if (OpeningReactions.IsInterrupted)
                {
                    IsComplete = true;
                    return;
                }
            }

            if (Stage == Stages.StartMotion)
            {
                if (HasCreatureTarget())
                {
                    StartingDistance = CombatFrame.Distance(ManeuverUser, Target);
                }

                Contact = Encounter.StartManeuverMotion(ManeuverUser, Maneuver.ManeuverName, Target);
                Stage = Stages.WaitForContact;
            }

            if (Stage == Stages.WaitForContact)
            {
                if (!Contact.IsReached())
                {
                    return;
                }

                if (IsManeuverLost())
                {
                    IsComplete = true;
                    return;
                }

                Stage = Stages.ApplyManeuver;
            }

            ManeuverUser.Combat.ActivityAttackCount = ActivityAttackCount;
            if (Target != null && Target != ManeuverUser && !Maneuver.TargetsCorpse && Encounter.Fight.Relations.IsHostile(ManeuverUser, Target))
            {
                ConditionRules.EndOnHostileAction(Target);
                ManeuverUser.ActiveSpells.NoteHostileAction();
            }

            Maneuver.Apply(Encounter.Fight, ManeuverUser, Target, RandomHelper.Next(20) + 1);
            ManeuverUser.Combat.ActivityAttackCount = -1;
            Encounter.FollowManeuverResult(ManeuverUser, Maneuver.ManeuverName, Target);
            IsComplete = true;
        }

        private bool HasCreatureTarget()
        {
            return Target != null && Target != ManeuverUser && !Maneuver.TargetsCorpse;
        }

        // What the maneuver was reaching for is gone (OverworldEncounter.GetLostBlowReason): it ends there.
        private bool IsManeuverLost()
        {
            if (!HasCreatureTarget())
            {
                return false;
            }

            string LostBlowReason = Encounter.GetLostBlowReason(ManeuverUser, Target, null, false, StartingDistance);
            if (LostBlowReason.Length == 0)
            {
                return false;
            }

            Encounter.Fight.Report(OverworldEncounter.CreateLostBlowLine(ManeuverUser, ManeuverName, Target, LostBlowReason));
            return true;
        }
    }
}
