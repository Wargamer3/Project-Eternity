using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Each die of the damage of the Strike counts as its highest face. Runs at the Before Strike Damage moment.
    public sealed class StrikeMaximumDamageEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Strike Maximum Damage";

        public StrikeMaximumDamageEffect()
            : base(Name, false)
        {
        }

        public StrikeMaximumDamageEffect(LifeSimCharacterParams Params)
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
            Params.BattleContext.Roll.DealsMaximumDamage = true;
            return "Deals the most damage";
        }

        protected override BaseEffect DoCopy()
        {
            StrikeMaximumDamageEffect NewEffect = new StrikeMaximumDamageEffect(Params);
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
