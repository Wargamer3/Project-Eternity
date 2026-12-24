using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A creature the spell throws where its user chose can use its reaction for a melee Strike against an enemy in reach where it lands. Runs at the Spell Cast moment.
    public sealed class SpellOfferedStrikeEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Offered Strike";

        public SpellOfferedStrikeEffect()
            : base(Name, false)
        {
        }

        public SpellOfferedStrikeEffect(LifeSimCharacterParams Params)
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
            Params.SpellCastContext.Outcome.OffersStrikeAfterToss = true;
            return "Offers a Strike";
        }

        protected override BaseEffect DoCopy()
        {
            SpellOfferedStrikeEffect NewEffect = new SpellOfferedStrikeEffect(Params);
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
