using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The fog or the smoke that conceals the character hides it, until a creature finds it. Runs at the Refresh Passive Bonuses moment.
    public sealed class PassiveHidesInFogEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Hides In Fog";

        public PassiveHidesInFogEffect()
            : base(Name, false)
        {
        }

        public PassiveHidesInFogEffect(LifeSimCharacterParams Params)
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
            Params.BattleContext.Self.Combat.HidesInFog = true;
            return "Hides in fog";
        }

        protected override BaseEffect DoCopy()
        {
            PassiveHidesInFogEffect NewEffect = new PassiveHidesInFogEffect(Params);
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
