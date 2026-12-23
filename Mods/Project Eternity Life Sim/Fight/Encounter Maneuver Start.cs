using System.Collections.Generic;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// A maneuver whose cost is paid: the foe it is used on answers it and can make its user waste it, the combatants watching its user react when it is a move action or a
    /// manipulate action, then its user makes the motion of it unless one of them interrupts it, and the maneuver applies when that motion reaches its target.
    /// </summary>
    public sealed class EncounterManeuverStart : EncounterSequence
    {
        public enum Stages { WaitForHostileActionAnswers, OfferReactions, StartMotion, WaitForContact, ApplyManeuver }

        private readonly OverworldEncounter Encounter;
        private readonly PlayerCharacter ManeuverUser;
        private readonly EncounterManeuver Maneuver;
        private readonly PlayerCharacter Target;
        private readonly int ActivityAttackCount;
        private readonly bool IsManipulateAction;
        // Null for a maneuver at no creature, and for one that casts a spell, whose cast is answered itself (EncounterSpellCast).
        private readonly HostileAction ManeuverAction;
        private readonly EncounterHostileActionOffer HostileActionOffer;
        private Stages Stage;
        private EncounterWatcherReactions OpeningReactions;
        private StrikeContact Contact;

        public EncounterManeuverStart(OverworldEncounter Encounter, PlayerCharacter ManeuverUser, CharacterCapability Capability, EncounterManeuver Maneuver, PlayerCharacter Target,
            int ActivityAttackCount)
        {
            this.Encounter = Encounter;
            this.ManeuverUser = ManeuverUser;
            this.Maneuver = Maneuver;
            this.Target = Target;
            this.ActivityAttackCount = ActivityAttackCount;
            Stage = Stages.OfferReactions;
            if (Maneuver.CastsSpell)
            {
                return;
            }

            IsManipulateAction = SaveEffect.HasTraitName(Capability.ListTraitsRelativePath, "Manipulate");
            if (Target != null && !Maneuver.TargetsCorpse)
            {
                // A maneuver that makes Strikes isn't an attack itself: each of its Strikes is.
                ManeuverAction = new HostileAction(Encounter.Fight, ManeuverUser, Target, SaveEffect.HasTraitName(Capability.ListTraitsRelativePath, "Attack"));
                HostileActionOffer = new EncounterHostileActionOffer(Encounter.Fight, ManeuverAction);
                Stage = Stages.WaitForHostileActionAnswers;
            }
        }

        public override void PlayStages()
        {
            if (Stage == Stages.WaitForHostileActionAnswers)
            {
                HostileActionOffer.PlayStages();
                if (!HostileActionOffer.IsComplete)
                {
                    return;
                }

                if (ManeuverAction.IsWasted)
                {
                    IsComplete = true;
                    return;
                }

                Stage = Stages.OfferReactions;
            }

            if (Stage == Stages.OfferReactions)
            {
                if (Maneuver.ProvokesMovementReactions)
                {
                    OpeningReactions = new EncounterWatcherReactions(Encounter, ManeuverUser, new HashSet<PlayerCharacter>(), true, false, false, LifeSimRequirement.OpponentMovementRequirementName);
                }
                else if (IsManipulateAction)
                {
                    OpeningReactions = new EncounterWatcherReactions(Encounter, ManeuverUser, EncounterWatcherReactions.Openings.ManipulateAction);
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
                Contact = Encounter.StartManeuverMotion(ManeuverUser, Maneuver.Motion, Target);
                Stage = Stages.WaitForContact;
            }

            if (Stage == Stages.WaitForContact)
            {
                if (!Contact.IsReached())
                {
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
            Encounter.FollowManeuverResult(ManeuverUser, Maneuver.Motion, Target);
            IsComplete = true;
        }
    }
}
