using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character keeps its shield raised without an action until it leaves its stance.
    public sealed class PassiveStanceRaisedShieldEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Stance Raised Shield";

        public PassiveStanceRaisedShieldEffect()
            : base(Name, false)
        {
        }

        public PassiveStanceRaisedShieldEffect(LifeSimCharacterParams Params)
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
            Params.BattleContext.Self.Combat.StanceRaisesShield = true;
            return "Shield kept raised";
        }

        protected override BaseEffect DoCopy()
        {
            PassiveStanceRaisedShieldEffect NewEffect = new PassiveStanceRaisedShieldEffect(Params);
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
