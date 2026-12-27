using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character sees through smoke, mist, dust and the like: they conceal nobody from it.
    public sealed class PassiveFogSightEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Fog Sight";

        public PassiveFogSightEffect()
            : base(Name, false)
        {
        }

        public PassiveFogSightEffect(LifeSimCharacterParams Params)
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
            Params.BattleContext.Self.Combat.SightTraining.SeesThroughFog = true;
            return "Sees through fog";
        }

        protected override BaseEffect DoCopy()
        {
            return new PassiveFogSightEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
