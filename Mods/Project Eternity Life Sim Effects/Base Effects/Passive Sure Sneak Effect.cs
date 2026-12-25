using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A Sneak the character fails, but not critically, succeeds. Runs at the Refresh Passive Bonuses moment.
    public sealed class PassiveSureSneakEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Sure Sneak";

        public PassiveSureSneakEffect()
            : base(Name, false)
        {
        }

        public PassiveSureSneakEffect(LifeSimCharacterParams Params)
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
            Params.BattleContext.Self.Combat.SneaksSurely = true;
            return "Sure Sneak";
        }

        protected override BaseEffect DoCopy()
        {
            PassiveSureSneakEffect NewEffect = new PassiveSureSneakEffect(Params);
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
