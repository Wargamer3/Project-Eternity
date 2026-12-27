using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A character that jumps off walls jumps off larger creatures too, as if they were walls (Life Sim Passive Wall Hold). Runs at the Refresh Passive Bonuses moment.
    public sealed class PassiveHoldsOntoCreaturesEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Holds Onto Creatures";

        public PassiveHoldsOntoCreaturesEffect()
            : base(Name, false)
        {
        }

        public PassiveHoldsOntoCreaturesEffect(LifeSimCharacterParams Params)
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
            Params.BattleContext.Self.Combat.WallHolds.HoldsOntoCreatures = true;
            return "Jumps off larger creatures";
        }

        protected override BaseEffect DoCopy()
        {
            return new PassiveHoldsOntoCreaturesEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
