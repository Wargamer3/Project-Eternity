using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid while a spell of a foe affects the character, or a condition it left.
    public sealed class CharacterUnderFoeSpellRequirement : LifeSimRequirement
    {
        public CharacterUnderFoeSpellRequirement()
            : this(null)
        {
        }

        public CharacterUnderFoeSpellRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Character Under Foe Spell", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
        }

        protected override void DoSave(BinaryWriter BW)
        {
        }

        public override bool CanActivatePassive()
        {
            PlayerCharacter Self = Params.BattleContext.Self;
            CombatRelations Relations = Params.BattleContext.Fight.Relations;
            foreach (ActiveSpell AffectingSpell in Self.ActiveSpells.GetAffectingSpells())
            {
                if (!AffectingSpell.CastSpell.IsAction() && Relations.IsHostile(AffectingSpell.SpellUser, Self))
                {
                    return true;
                }
            }

            foreach (ActiveCondition HeldCondition in Self.Combat.Conditions)
            {
                ActiveSpell OriginSpell = HeldCondition.OriginSpell;
                if (OriginSpell != null && !OriginSpell.CastSpell.IsAction() && Relations.IsHostile(OriginSpell.SpellUser, Self))
                {
                    return true;
                }
            }

            return false;
        }

        public override BaseSkillRequirement Copy()
        {
            CharacterUnderFoeSpellRequirement NewRequirement = new CharacterUnderFoeSpellRequirement(Params);
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
