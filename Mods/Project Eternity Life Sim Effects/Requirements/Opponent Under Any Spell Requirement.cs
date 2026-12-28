using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when a spell affects the opponent, whoever cast it.
    public sealed class OpponentUnderAnySpellRequirement : LifeSimRequirement
    {
        public OpponentUnderAnySpellRequirement()
            : this(null)
        {
        }

        public OpponentUnderAnySpellRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Opponent Under Any Spell", Params)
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
            // A cast is prepared without a target to know what it needs, before its user chooses one.
            if (Params.BattleContext.Opponent == null)
            {
                return false;
            }

            foreach (ActiveSpell AffectingSpell in Params.BattleContext.Opponent.ActiveSpells.GetAffectingSpells())
            {
                if (!AffectingSpell.CastSpell.IsAction())
                {
                    return true;
                }
            }

            return false;
        }

        public override BaseSkillRequirement Copy()
        {
            return new OpponentUnderAnySpellRequirement(Params);
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
