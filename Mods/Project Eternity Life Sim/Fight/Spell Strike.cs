using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// A Strike a spell has its user make, with the rules it follows. The skills of the spell tell it from the other Strikes of its user by the spell that makes it.
    /// </summary>
    public sealed class SpellStrike
    {
        public readonly ActiveSpell MakingSpell;
        public readonly SpellStrikeRules Rules;
        // The Strikes it is made together with. Null for one that counts on its own.
        public readonly SpellStrikeGroup Group;
        // The hits of the earlier Strikes of the spell, whose damage is combined with that of this one against the defenses of a creature they struck. Null for a Strike whose
        // damage counts on its own.
        public readonly List<StrikeContext> ListCombinedHit;
        // The Strike the spell made before this one. Null for the first.
        public StrikeContext PreviousStrike;
        // The precision damage counts for one of the combined hits alone.
        private readonly bool AddsPrecisionOnce;
        // The spell attack modifier of the cast, and the spellcasting attribute of its source, for a Strike rolled as a spell attack.
        public readonly int SpellAttackBonus;
        public readonly int SpellcastingModifier;
        // The spell is a reaction to what triggered it.
        public readonly bool IsReaction;

        public SpellStrike(LifeSimSpellCastContext SpellCastContext, SpellStrikeRules Rules, SpellStrikeGroup Group)
            : this(SpellCastContext, Rules, Group, null)
        {
        }

        public SpellStrike(LifeSimSpellCastContext SpellCastContext, SpellStrikeRules Rules, SpellStrikeGroup Group, List<StrikeContext> ListCombinedHit)
        {
            this.Rules = Rules;
            this.Group = Group;
            this.ListCombinedHit = ListCombinedHit;
            MakingSpell = SpellCastContext.LastingSpell;
            IsReaction = SpellCastContext.Trigger != null;
            AddsPrecisionOnce = SpellCastContext.AddsPrecisionOnce;
            if (Rules.UsesSpellAttack)
            {
                PlayerCharacter SpellUser = MakingSpell.SpellUser;
                SpellAttackBonus = SpellCastContext.AttackBonus;
                SpellcastingModifier = SpellUser.GetAttributeModifier(SpellUser.Combat.GetSpellcastingSource(SpellCastContext.SourceName).Attribute);
            }
        }

        // True when the attack roll already used good fortune, which nothing rerolls then.
        public bool UsesFortune()
        {
            return Group != null && Group.Rules.UsesFortune;
        }

        // True when the precision damage was dealt to the creature by an earlier hit its damage is combined with.
        public bool HasAddedPrecision(PlayerCharacter StruckCreature)
        {
            if (!AddsPrecisionOnce || ListCombinedHit == null)
            {
                return false;
            }

            foreach (StrikeContext CombinedHit in ListCombinedHit)
            {
                if (CombinedHit.Target == StruckCreature && CombinedHit.Roll.GetPrecisionDice().Count > 0)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
