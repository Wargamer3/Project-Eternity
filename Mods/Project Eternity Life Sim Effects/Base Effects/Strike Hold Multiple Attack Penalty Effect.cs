using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The Strike does not count toward the multiple attack penalty of the attacks that follow it.
    public sealed class StrikeHoldMultipleAttackPenaltyEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Strike Hold Multiple Attack Penalty";

        public StrikeHoldMultipleAttackPenaltyEffect()
            : base(Name, false)
        {
        }

        public StrikeHoldMultipleAttackPenaltyEffect(LifeSimCharacterParams Params)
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
            Params.BattleContext.Roll.HoldPenalty = true;

            return "Holds the multiple attack penalty";
        }

        protected override BaseEffect DoCopy()
        {
            StrikeHoldMultipleAttackPenaltyEffect NewEffect = new StrikeHoldMultipleAttackPenaltyEffect(Params);

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
