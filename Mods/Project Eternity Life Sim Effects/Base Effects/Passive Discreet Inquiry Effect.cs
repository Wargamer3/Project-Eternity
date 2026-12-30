using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Nobody notices what the character really asks about when it asks around.
    public sealed class PassiveDiscreetInquiryEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Discreet Inquiry";

        public PassiveDiscreetInquiryEffect()
            : base(Name, false)
        {
        }

        public PassiveDiscreetInquiryEffect(LifeSimCharacterParams Params)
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
            Params.BattleContext.Self.SocialTraining.IsDiscreet = true;
            return "Discreet";
        }

        protected override BaseEffect DoCopy()
        {
            PassiveDiscreetInquiryEffect NewEffect = new PassiveDiscreetInquiryEffect(Params);
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
