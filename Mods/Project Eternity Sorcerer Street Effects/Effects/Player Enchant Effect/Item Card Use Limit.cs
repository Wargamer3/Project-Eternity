using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class ItemCardUseLimitEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Item Card Use Limit";

        public ItemCardUseLimitEffect()
            : base(Name, false)
        {
        }

        public ItemCardUseLimitEffect(SorcererStreetBattleParams Params)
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

        protected override string DoExecuteSorcererStreetEffect()
        {
            Params.GlobalPlayerContext.ActivePlayer.GetCurrentAbilities(LocalContext.EffectActivationPhase).ItemLimit = true;

            return "Item Card Use Limit";
        }

        protected override BaseEffect DoCopy()
        {
            return new ItemCardUseLimitEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
