using System.IO;
using System.Collections.Generic;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Effects;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{//The player can use territory commands on any of their territories.
    public sealed class EnchantVoiceOfTheEmperorEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Enchant Voice of the Emperor";

        public EnchantVoiceOfTheEmperorEffect()
            : base(Name, false)
        {
        }

        public EnchantVoiceOfTheEmperorEffect(SorcererStreetBattleParams Params)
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
            TerritoryCommandEffect NewTerritoryCommandEffect = new TerritoryCommandEffect(Params);
            NewTerritoryCommandEffect.Lifetime[0].LifetimeType = SkillEffect.LifetimeTypeTurns;
            NewTerritoryCommandEffect.Lifetime[0].LifetimeTypeValue = 1;

            Params.GlobalPlayerContext.ActivePlayer.Enchant = EnchantHelper.CreatePassiveEnchant(Name, new List<BaseEffect>() { NewTerritoryCommandEffect }, IconHolder.Icons.sprPlayerTerritory);
            return "Voice of the Emperor";
        }

        protected override BaseEffect DoCopy()
        {
            return new EnchantVoiceOfTheEmperorEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
