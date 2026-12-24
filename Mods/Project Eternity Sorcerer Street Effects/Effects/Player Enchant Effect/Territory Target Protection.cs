using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    //No territory of the player can be targeted by spells or territory abilities, except those that remove enchantments.
    public sealed class TerritoryTargetProtectionEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Territory Target Protection";

        public TerritoryTargetProtectionEffect()
            : base(Name, false)
        {
        }

        public TerritoryTargetProtectionEffect(SorcererStreetBattleParams Params)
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
            Params.GlobalPlayerContext.ActivePlayer.GetCurrentAbilities(LocalContext.EffectActivationPhase).TerritoryTargetProtection = true;
            return null;
        }

        protected override BaseEffect DoCopy()
        {
            return new TerritoryTargetProtectionEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
