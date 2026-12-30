using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The Strike hurts nobody: only what else it does on a hit counts, as a blow at a knee that slows.
    public sealed class StrikeDealsNoDamageEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Strike Deals No Damage";

        public StrikeDealsNoDamageEffect()
            : base(Name, false)
        {
        }

        public StrikeDealsNoDamageEffect(LifeSimCharacterParams Params)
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
            Params.BattleContext.Roll.DealsNoDamage = true;
            return "No damage";
        }

        protected override BaseEffect DoCopy()
        {
            return new StrikeDealsNoDamageEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
