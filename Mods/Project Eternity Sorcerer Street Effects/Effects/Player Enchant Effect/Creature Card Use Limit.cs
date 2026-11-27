using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class CreatureCardUseLimitEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Creature Card Use Limit";

        public CreatureCardUseLimitEffect()
            : base(Name, false)
        {
        }

        public CreatureCardUseLimitEffect(SorcererStreetBattleParams Params)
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
            Params.GlobalPlayerContext.ActivePlayer.GetCurrentAbilities(LocalContext.EffectActivationPhase).CreatureLimit = true;

            return "Creature Card Use Limit";
        }

        protected override BaseEffect DoCopy()
        {
            return new CreatureCardUseLimitEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
