using System.Collections.Generic;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A reaction a creature can use: a skill one of its traits gives it, or a reaction spell it knows, whose skills carry the trigger.
    // The offer of a moment keeps the reactions whose skills act at that moment.
    public sealed class CharacterReaction
    {
        public readonly PlayerCharacter Reactor;
        public readonly BaseAutomaticSkill ReactionSkill;
        public readonly string ReactionName;
        // The spell the reaction casts. Null for a reaction a trait gives.
        public readonly CastableSpell ReactionSpell;

        public CharacterReaction(PlayerCharacter Reactor, BaseAutomaticSkill ReactionSkill, string ReactionName, CastableSpell ReactionSpell)
        {
            this.Reactor = Reactor;
            this.ReactionSkill = ReactionSkill;
            this.ReactionName = ReactionName;
            this.ReactionSpell = ReactionSpell;
        }

        // True when the reaction acts at the moment the context describes. A spell must also be castable now, and the creature it would reach not immune to it.
        public bool CanUse(Skirmish Fight, string MomentRequirementName, ReactionTrigger Trigger)
        {
            if (ReactionSpell == null)
            {
                return ReactionSkill.CanAddSkillEffectsToTarget(MomentRequirementName);
            }

            return ReactionSpell.CanCastAsReaction(Fight, ReactionSkill, MomentRequirementName, Trigger);
        }

        // True while the creature still has the reaction, as when the answer to its offer comes later: a trait still gives it the skill, or it still knows the spell.
        public bool IsKept()
        {
            if (ReactionSpell == null)
            {
                return Reactor.GetTraitSkills().Contains(ReactionSkill);
            }

            return Reactor.Spells.Knows(ReactionSpell.CastSpell.RelativePath);
        }

        // The creatures the reactor chooses from for its reaction spell, as the creature a transposition swaps in. Empty when there is no choice:
        // a trait's reaction, a spell without a target, or one whose only target is a creature of the trigger, as the attacker or the attacked creature.
        public List<PlayerCharacter> GetTargetChoices(Skirmish Fight, ReactionTrigger Trigger)
        {
            if (ReactionSpell == null || ReactionSpell.CastSpell.TargetType == Spell.TargetTypes.None)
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

        // True when the AI uses the reaction: always for a trait's reaction. For a spell, the effects of its moment must say it is worth it (PreviewForAI),
        // as a flight away only for a creature that fights at range, and the creature it is cast at must fit: a hostile one for a spell with a defense,
        // as a foe that saves, and one that isn't hostile otherwise, as an ally it protects.
        public bool IsWorthAI(Skirmish Fight, string MomentRequirementName, ReactionTrigger Trigger)
        {
            if (ReactionSpell == null)
            {
                return true;
            }

            if (ReactionSpell.CastSpell.TargetType == Spell.TargetTypes.None || GetTargetChoices(Fight, Trigger).Count == 0)
            {
                PlayerCharacter CastTarget = GetCastTarget(Fight, Trigger);
                if (CastTarget != null && Fight.Relations.IsHostile(Reactor, CastTarget) != (ReactionSpell.CastSpell.Defense != Spell.Defenses.None))
                {
                    return false;
                }
            }

            return ReactionSpell.IsReactionWorthAI(Fight, ReactionSkill, MomentRequirementName, Trigger);
        }

        // Uses the reaction once it was spent: the skill of a trait acts at the moment, and a spell is cast at the creature given as the reaction to what triggered it.
        public void Activate(Skirmish Fight, string MomentRequirementName, ReactionTrigger Trigger, PlayerCharacter CastTarget)
        {
            if (ReactionSpell == null)
            {
                ReactionSkill.AddSkillEffectsToTarget(MomentRequirementName);
                return;
            }

            ReactionSpell.CastAsReaction(Fight, MomentRequirementName, Trigger, CastTarget);
        }
    }
}
