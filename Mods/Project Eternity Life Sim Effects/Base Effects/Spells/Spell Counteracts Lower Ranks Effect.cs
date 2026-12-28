using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The counteract of the spell needs no check: it ends an effect of a lower rank than its own, and no other. Added at the Spell Cast moment, with Spell Counteract.
    public sealed class SpellCounteractsLowerRanksEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Counteracts Lower Ranks";

        public SpellCounteractsLowerRanksEffect()
            : base(Name, false)
        {
        }

        public SpellCounteractsLowerRanksEffect(LifeSimCharacterParams Params)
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
        {
            Params.SpellCastContext.Counteract.EndsLowerRanks = true;
            return "Counteracts lower ranks";
        }
        }

        protected override BaseEffect DoCopy()
        {
            return new SpellCounteractsLowerRanksEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
