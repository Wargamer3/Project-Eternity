using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character Sneaks up to its full Speed, wherever it is.
    public sealed class PassiveFullSpeedSneakEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Full Speed Sneak";

        public PassiveFullSpeedSneakEffect()
            : base(Name, false)
        {
        }

        public PassiveFullSpeedSneakEffect(LifeSimCharacterParams Params)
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
            Params.BattleContext.Self.Combat.SneaksAtFullSpeed = true;
            return "Sneaks at full Speed";
        }

        protected override BaseEffect DoCopy()
        {
            return new PassiveFullSpeedSneakEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
