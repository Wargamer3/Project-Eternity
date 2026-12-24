using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    //Neutralizes every spell or territory ability that targets the player, except those that remove enchantments.
    public sealed class NeutralizeSpellsEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Neutralize Spells";

        public NeutralizeSpellsEffect()
            : base(Name, false)
        {
        }

        public NeutralizeSpellsEffect(SorcererStreetBattleParams Params)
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
            Params.GlobalPlayerContext.ActivePlayer.GetCurrentAbilities(LocalContext.EffectActivationPhase).NeutralizeSpells = true;
            return null;
        }

        protected override BaseEffect DoCopy()
        {
            return new NeutralizeSpellsEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
