using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character keeps a disguise at hand and can put it on at once.
    public sealed class PassiveUsualDisguiseEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Usual Disguise";

        public PassiveUsualDisguiseEffect()
            : base(Name, false)
        {
        }

        public PassiveUsualDisguiseEffect(LifeSimCharacterParams Params)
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
            Params.BattleContext.Self.SocialTraining.HasUsualDisguise = true;
            return "Disguise at hand";
        }

        protected override BaseEffect DoCopy()
        {
            PassiveUsualDisguiseEffect NewEffect = new PassiveUsualDisguiseEffect(Params);
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
