using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The creature is not off-guard to hidden or flanking creatures of its level or lower, nor to their surprise. Runs at the Refresh Passive Bonuses moment.
    public sealed class PassiveDeniesAdvantageEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Denies Advantage";

        public PassiveDeniesAdvantageEffect()
            : base(Name, false)
        {
        }

        public PassiveDeniesAdvantageEffect(LifeSimCharacterParams Params)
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
            Params.BattleContext.Self.Combat.DeniesAdvantage = true;
            return "Denies advantage";
        }

        protected override BaseEffect DoCopy()
        {
            PassiveDeniesAdvantageEffect NewEffect = new PassiveDeniesAdvantageEffect(Params);
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
