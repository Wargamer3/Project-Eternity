using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The Strike takes no penalty for dealing lethal damage with a nonlethal attack.
    public sealed class StrikeWaiveLethalPenaltyEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Strike Waive Lethal Penalty";

        public StrikeWaiveLethalPenaltyEffect()
            : base(Name, false)
        {
        }

        public StrikeWaiveLethalPenaltyEffect(LifeSimCharacterParams Params)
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
            Params.BattleContext.Roll.WaiveLethalPenalty = true;

            return "No lethal penalty";
        }

        protected override BaseEffect DoCopy()
        {
            StrikeWaiveLethalPenaltyEffect NewEffect = new StrikeWaiveLethalPenaltyEffect(Params);

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
