using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character can stop on the water it crosses: its feet stay on the surface. Added with Passive Water Stride, at the Refresh Passive Bonuses moment.
    public sealed class PassiveStandsOnWaterEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Stands On Water";

        public PassiveStandsOnWaterEffect()
            : base(Name, false)
        {
        }

        public PassiveStandsOnWaterEffect(LifeSimCharacterParams Params)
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
            Params.BattleContext.Self.Combat.StandsOnWater = true;
            return "Stands on water";
        }

        protected override BaseEffect DoCopy()
        {
            return new PassiveStandsOnWaterEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
