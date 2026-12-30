using System.Collections.Generic;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A reaction a creature can use: a skill one of its traits or a lasting spell gives it, or a reaction spell it knows or prepared, whose skills carry the trigger.
    // The offer of a moment keeps the reactions whose skills act at that moment.
    public sealed class CharacterReaction
    {
        public readonly PlayerCharacter Reactor;
        public readonly BaseAutomaticSkill ReactionSkill;
        public readonly string ReactionName;
        // The spell the reaction casts. Null for a reaction a trait or a lasting spell gives.
        public readonly CastableSpell ReactionSpell;
        // The lasting spell that gives the reaction, whose skill acts with the rank and the choice of its cast. Null for the others.
        private readonly ActiveSpell GivingSpell;
        // The skill acts at once at its moment, as a mantle that burns what touches it: the creature isn't asked, and it spends no reaction.
        public readonly bool ActsWithoutReaction;
        // The moments the fight offers reactions at.
        private static readonly List<string> ListOfferedMoment = new List<string>()
        {
            LifeSimRequirement.UsesAnActionRequirementName,
            LifeSimRequirement.TargetedByHostileActionRequirementName,
            LifeSimRequirement.BeforeTargetedByAttackRequirementName,
            LifeSimRequirement.TargetedAttackWouldHitRequirementName,
            LifeSimRequirement.TargetedAttackHitRequirementName,
            LifeSimRequirement.AfterTargetedAttackMissedRequirementName,
            LifeSimRequirement.AfterTargetedAttackRollRequirementName,
            LifeSimRequirement.DefensiveRollRequirementName,
            LifeSimRequirement.WouldTakeDamageRequirementName,
            LifeSimRequirement.TookDamageRequirementName,
            LifeSimRequirement.DealtDamageRequirementName,
            LifeSimRequirement.BeforeSaveRequirementName,
            LifeSimRequirement.SaveResultRequirementName,
            LifeSimRequirement.CastsSpellRequirementName,
            LifeSimRequirement.AllyReactionBenefitRequirementName,
            LifeSimRequirement.WouldBeReducedToZeroHitPointsRequirementName,
            LifeSimRequirement.ReducedToZeroHitPointsRequirementName,
            LifeSimRequirement.WouldDieRequirementName,
            LifeSimRequirement.DiesRequirementName,
            LifeSimRequirement.LandsFromFallRequirementName,
            LifeSimRequirement.LandedUnharmedRequirementName,
            LifeSimRequirement.GainsConditionRequirementName,
            LifeSimRequirement.CheckResultRequirementName,
            LifeSimRequirement.RegainsConsciousnessRequirementName,
            LifeSimRequirement.TouchedRequirementName,
            LifeSimRequirement.GrabbedRequirementName,
            LifeSimRequirement.EscapesRequirementName,
            LifeSimRequirement.OpponentMovementRequirementName,
            LifeSimRequirement.OpponentMovedRequirementName,
            LifeSimRequirement.FinishedMoveRequirementName,
            LifeSimRequirement.OpponentEntersSpaceRequirementName,
            LifeSimRequirement.OpponentOpeningRequirementName,
            LifeSimRequirement.OwnRollFailsRequirementName,
            LifeSimRequirement.AllyRollFailsRequirementName,
            LifeSimRequirement.FateTwistedRequirementName,
            LifeSimRequirement.GrowsRequirementName,
            LifeSimRequirement.AllyTransformsRequirementName,
            LifeSimRequirement.SeekFailsRequirementName,
            LifeSimRequirement.SeekFindsRequirementName,
            LifeSimRequirement.WouldBeMovedRequirementName,
            LifeSimRequirement.CompletesLastActionRequirementName,
            LifeSimRequirement.CastsOwnSpellRequirementName,
            LifeSimRequirement.MadeStrikePairRequirementName
        };

        public CharacterReaction(PlayerCharacter Reactor, BaseAutomaticSkill ReactionSkill, string ReactionName, CastableSpell ReactionSpell)
        {
            this.Reactor = Reactor;
            this.ReactionSkill = ReactionSkill;
            this.ReactionName = ReactionName;
            this.ReactionSpell = ReactionSpell;
            ActsWithoutReaction = LifeSimRequirement.HasRequirement(ReactionSkill, LifeSimRequirement.ActsWithoutReactionRequirementName);
        }

        // A reaction the lasting spell gives, under the name of the spell.
        public CharacterReaction(PlayerCharacter Reactor, BaseAutomaticSkill ReactionSkill, ActiveSpell GivingSpell)
            : this(Reactor, ReactionSkill, GivingSpell.CastSpell.Name, null)
        {
            this.GivingSpell = GivingSpell;
        }

        // True when the spell gives a reaction, or an answer without one, while it lasts. What triggers a spell cast as a reaction doesn't act again.
        public static bool IsGivenBy(Spell LastingSpell)
        {
            return LastingSpell.CastingTime != Spell.CastingTimes.Reaction && HasTrigger(LastingSpell);
        }

        // True for a spell that costs a reaction and that nothing triggers: its user casts it when it wants to, as a pipe that points out a foe.
        public static bool IsWithoutTrigger(Spell ReactionSpell)
        {
            return ReactionSpell.CastingTime == Spell.CastingTimes.Reaction && ReactionSpell.ListActiveSkill.Count > 0 && !HasTrigger(ReactionSpell);
        }

        // True when a skill of the spell acts at a moment the fight offers reactions at.
        private static bool HasTrigger(Spell OfferedSpell)
        {
            foreach (BaseAutomaticSkill SpellSkill in OfferedSpell.ListActiveSkill)
            {
                foreach (string OfferedMoment in ListOfferedMoment)
                {
                    if (LifeSimRequirement.HasRequirement(SpellSkill, OfferedMoment))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        // True when both cast the same spell or action, whatever brings it and the option chosen.
        public bool CastsSameSpellAs(CharacterReaction OtherReaction)
        {
            return ReactionSpell != null && OtherReaction.ReactionSpell != null && ReactionSpell.CastSpell.RelativePath == OtherReaction.ReactionSpell.CastSpell.RelativePath;
        }

        // True for one of the options of a spell or an action, each of which is offered on its own.
        public bool HasOption()
        {
            return ReactionSpell != null && ReactionSpell.Choice.Length > 0;
        }

        // The option alone, for a menu that shows those of the same reaction.
        public string GetOptionName()
        {
            return ReactionSpell.Choice;
        }

        // True when the creature has a reaction left for it, or needs none.
        public bool IsAvailable(Skirmish Fight)
        {
            return ActsWithoutReaction || Fight.HasReaction(Reactor, GetUseName());
        }

        // An extra reaction for a spell or an action counts for each of its options.
        private string GetUseName()
        {
            if (ReactionSpell != null)
            {
                return ReactionSpell.CastSpell.Name;
            }

            return ReactionName;
        }

        // Spends the creature's reaction. True when it had one, or needs none.
        public bool Spend(Skirmish Fight)
        {
            return ActsWithoutReaction || Fight.SpendReaction(Reactor, GetUseName());
        }

        // True when the reaction acts at the moment the context describes. A spell must also be castable now, and the creature it would reach not immune to it.
        public bool CanUse(Skirmish Fight, string MomentRequirementName, ReactionTrigger Trigger)
        {
            if (GivingSpell != null)
            {
                return GivingSpell.SourceCastableSpell.CanReactWith(GivingSpell, ReactionSkill, Reactor, MomentRequirementName, Trigger);
            }

            if (ReactionSpell == null)
            {
                return CanUseTraitSkill(MomentRequirementName, Trigger);
            }

            return ReactionSpell.CanCastAsReaction(Fight, ReactionSkill, MomentRequirementName, Trigger);
        }

        // The skill of a trait or a feat reads what triggered it where those of the spells do, whatever spell is being cast.
        private bool CanUseTraitSkill(string MomentRequirementName, ReactionTrigger Trigger)
        {
            LifeSimSpellCastContext SpellCastContext = LifeSimCharacterParams.GlobalParams.SpellCastContext;
            ReactionTrigger CastTrigger = SpellCastContext.Trigger;
            SpellCastContext.Trigger = Trigger;
            bool CanAct = ReactionSkill.CanAddSkillEffectsToTarget(MomentRequirementName);
            SpellCastContext.Trigger = CastTrigger;
            return CanAct;
        }

        private void ActivateTraitSkill(string MomentRequirementName, ReactionTrigger Trigger)
        {
            LifeSimSpellCastContext SpellCastContext = LifeSimCharacterParams.GlobalParams.SpellCastContext;
            ReactionTrigger CastTrigger = SpellCastContext.Trigger;
            SpellCastContext.Trigger = Trigger;
            ReactionSkill.AddSkillEffectsToTarget(MomentRequirementName);
            SpellCastContext.Trigger = CastTrigger;
        }

        // True while the creature still has the reaction, as when the answer to its offer comes later: a trait or a lasting spell still gives it the skill,
        // or it still has the spell, known or prepared, or the action.
        public bool IsKept()
        {
            if (GivingSpell != null)
            {
                return GivingSpell.SpellUser.ActiveSpells.IsLasting(GivingSpell);
            }

            if (ReactionSpell == null)
            {
                return Reactor.GetTraitSkills().Contains(ReactionSkill);
            }

            foreach (Spell OwnedSpell in Reactor.GetReactionSpells())
            {
                if (OwnedSpell.RelativePath == ReactionSpell.CastSpell.RelativePath)
                {
                    return true;
                }
            }

            return false;
        }

        // The creatures the reactor chooses from for its reaction spell, as the creature a transposition swaps in. Empty when there is no choice:
        // a trait's reaction, a spell without a target, one whose only target is a creature of the trigger, as the attacker or the attacked creature,
        // or one that reaches several creatures, cast at all those it can, the nearest first (GetCastTargets).
        public List<PlayerCharacter> GetTargetChoices(Skirmish Fight, ReactionTrigger Trigger)
        {
            if (ReactionSpell == null || ReactionSpell.CastSpell.TargetType == Spell.TargetTypes.None || ReactionSpell.CastSpell.MaxTargetCount > 1)
            {
                return new List<PlayerCharacter>();
            }

            List<PlayerCharacter> ListReactionTarget = ReactionSpell.GetReactionTargets(Fight, Trigger);
            if (ListReactionTarget.Count == 1 && (ListReactionTarget[0] == Trigger.TriggeringCreature || ListReactionTarget[0] == Trigger.ThreatenedCreature))
            {
                ListReactionTarget.Clear();
            }

            return ListReactionTarget;
        }

        // The creature a reaction spell is cast at when its user has no choice to make: the only one it can target, or the one it reaches without a target.
        // Null for a trait's reaction, and for a spell cast on its user.
        public PlayerCharacter GetCastTarget(Skirmish Fight, ReactionTrigger Trigger)
        {
            if (ReactionSpell == null)
            {
                return null;
            }

            if (ReactionSpell.CastSpell.TargetType == Spell.TargetTypes.None)
            {
                return ReactionSpell.GetReactionTarget(Trigger);
            }

            return ReactionSpell.GetReactionTargets(Fight, Trigger)[0];
        }

        // True when the AI uses the reaction: always for a trait's reaction. One that follows a creature that moved, without a blow at it, must bring it nearer to its target.
        // For a spell, the effects of its moment must say it is worth it (PreviewForAI), as a flight away only for a creature that fights at range, and the creature it is
        // cast at must fit: a hostile one for a spell with a defense,
        // as a foe that saves, and one that isn't hostile for a spell without one, as an ally it protects. A spell without a defense cast at the triggering
        // creature, as a reload for an ally or a Disarm of an attacker, goes where its requirements say. At a save, the effects judge the creature that saves:
        // a predicted failure is cast at a foe. One whose user strikes or wrestles its target harms it as a spell with a defense does.
        public bool IsWorthAI(Skirmish Fight, string MomentRequirementName, ReactionTrigger Trigger)
        {
            bool StrikesMover = ReactionSpell != null && ReactionSpell.HarmsReactionTarget(Trigger);
            if (Trigger.Move != null && !StrikesMover)
            {
                bool OnlyMoves = GivingSpell == null || GivingSpell.SourceCastableSpell.OnlyMovesReactor(GivingSpell, ReactionSkill, Reactor, MomentRequirementName, Trigger);
                if (OnlyMoves)
                {
                    return GrantedMoveAI.IsWorthFollowing(Reactor, Trigger.Move);
                }
            }

            // What a creature does after a fall that didn't hurt it is a move.
            if (MomentRequirementName == LifeSimRequirement.LandedUnharmedRequirementName)
            {
                return GrantedMoveAI.IsWorthApproaching(Reactor);
            }

            if (ReactionSpell == null)
            {
                return true;
            }

            // A move away from a foe within its reach would be lost on the AI, which stays beside it.
            if (!ActsWithoutReaction && ReactionSpell.OnlyMovesUser(Trigger))
            {
                return GrantedMoveAI.IsWorthApproaching(Reactor);
            }

            if (ReactionSpell.CastSpell.TargetType == Spell.TargetTypes.None || GetTargetChoices(Fight, Trigger).Count == 0)
            {
                PlayerCharacter CastTarget = GetCastTarget(Fight, Trigger);
                bool HarmsTarget = ReactionSpell.HarmsReactionTarget(Trigger);
                bool IsSaveMoment = MomentRequirementName == LifeSimRequirement.BeforeSaveRequirementName || MomentRequirementName == LifeSimRequirement.SaveResultRequirementName;
                bool GoesWhereEffectsSay = CastTarget == Trigger.TriggeringCreature || (IsSaveMoment && CastTarget == Trigger.ThreatenedCreature);
                // A spell centered on its user, as an emanation, doesn't defend against its user.
                if (CastTarget != null && CastTarget != Reactor && (HarmsTarget || !GoesWhereEffectsSay) && Fight.Relations.IsEnemy(Reactor, CastTarget) != HarmsTarget)
                {
                    return false;
                }
            }

            return ReactionSpell.IsReactionWorthAI(Fight, ReactionSkill, MomentRequirementName, Trigger);
        }

        // The log tells the reaction of a trait or a feat that a creature spends. A spell cast as a reaction tells it itself.
        public void ReportUse(Skirmish Fight)
        {
            if (ReactionSpell == null && GivingSpell == null && !ActsWithoutReaction)
            {
                Fight.ReportOutcome(new CombatLogLine().AddCombatant(Reactor).AddText(" uses ").AddAction(ReactionName).AddText(" as a reaction."));
            }
        }

        // Uses the reaction once it was spent: the skill of a trait acts at the moment, that of a lasting spell in the spell's context, and a reaction spell is cast
        // at the creature given as the reaction to what triggered it. Returns the cast, or the save or attack the lasting spell starts, which the offer waits for
        // (EncounterReactionFollowUp). Null for a trait's reaction, or a spell that wasn't cast.
        public EncounterSequence Activate(Skirmish Fight, string MomentRequirementName, ReactionTrigger Trigger, PlayerCharacter CastTarget)
        {
            return Activate(Fight, MomentRequirementName, Trigger, CastTarget, null);
        }

        // DestinationChoice: where a reaction spell that teleports its user sends it (SpaceChoice). Null for a reaction without one.
        public EncounterSequence Activate(Skirmish Fight, string MomentRequirementName, ReactionTrigger Trigger, PlayerCharacter CastTarget, SpaceChoice DestinationChoice)
        {
            if (GivingSpell != null)
            {
                return GivingSpell.SourceCastableSpell.ReactWith(Fight, GivingSpell, ReactionSkill, Reactor, MomentRequirementName, Trigger);
            }

            if (ReactionSpell == null)
            {
                ActivateTraitSkill(MomentRequirementName, Trigger);
                return null;
            }

            // A spell that reaches several creatures is cast at all those it can, the nearest first, as a barrier around up to 5 creatures an area would harm.
            if (ReactionSpell.CastSpell.MaxTargetCount > 1)
            {
                List<PlayerCharacter> ListCastTarget = ReactionSpell.GetReactionTargets(Fight, Trigger);
                if (ListCastTarget.Count > ReactionSpell.CastSpell.MaxTargetCount)
                {
                    ListCastTarget.RemoveRange(ReactionSpell.CastSpell.MaxTargetCount, ListCastTarget.Count - ReactionSpell.CastSpell.MaxTargetCount);
                }

                return ReactionSpell.CastAsReaction(Fight, MomentRequirementName, Trigger, ListCastTarget, ActsWithoutReaction);
            }

            CastableSpell CastSpell = ReactionSpell;
            if (DestinationChoice != null && DestinationChoice.HasDestination)
            {
                CastSpell = ReactionSpell.CreateWithDestination(DestinationChoice.Destination);
            }

            return CastSpell.CastAsReaction(Fight, MomentRequirementName, Trigger, CastTarget, ActsWithoutReaction);
        }
    }
}
