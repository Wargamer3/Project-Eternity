using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The range increments of the ranged and thrown weapons of the character are twice as long. Runs at the Refresh Passive Bonuses moment.
    public sealed class PassiveFarShotEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Far Shot";

        public PassiveFarShotEffect()
            : base(Name, false)
        {
        }

        public PassiveFarShotEffect(LifeSimCharacterParams Params)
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
            Params.BattleContext.Self.Combat.FarShot = true;
            return "Shoots twice as far";
        }

        protected override BaseEffect DoCopy()
        {
            PassiveFarShotEffect NewEffect = new PassiveFarShotEffect(Params);
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
