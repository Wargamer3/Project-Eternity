using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character and its companions flank a foe next to both of them wherever they stand around it. Runs at the Refresh Passive Bonuses moment.
    public sealed class PassiveFlanksWithCompanionEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Flanks With Companion";

        public PassiveFlanksWithCompanionEffect()
            : base(Name, false)
        {
        }

        public PassiveFlanksWithCompanionEffect(LifeSimCharacterParams Params)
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
            Params.BattleContext.Self.Combat.FlanksWithCompanions = true;
            return "Flanks with its companions";
        }

        protected override BaseEffect DoCopy()
        {
            PassiveFlanksWithCompanionEffect NewEffect = new PassiveFlanksWithCompanionEffect(Params);
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
