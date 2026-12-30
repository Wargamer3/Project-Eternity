using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell attack roll of the spell is made with mythic proficiency: 10 plus the level of the spell user. Added at the Spell Cast moment.
    public sealed class SpellMythicAttackEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Mythic Attack";

        public SpellMythicAttackEffect()
            : base(Name, false)
        {
        }

        public SpellMythicAttackEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
        }

        protected override void Save(BinaryWriter BW)
        {
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            PlayerCharacter SpellUser = SpellCastContext.LastingSpell.SpellUser;
            SpellCastContext.AttackBonus += MythicProficiency.GetAddedBonus(SpellUser, RollNames.SpellAttack);
            return "Mythic spell attack";
        }

        protected override BaseEffect DoCopy()
        {
            return new SpellMythicAttackEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
