using System.IO;
using System.Collections.Generic;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{//Neutralizes the next spell or territory ability that targets the player.
    public sealed class EnchantMagicResistanceEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Enchant Magic Resistance";

        public EnchantMagicResistanceEffect()
            : base(Name, false)
        {
        }

        public EnchantMagicResistanceEffect(SorcererStreetBattleParams Params)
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
            NeutralizeNextSpellEffect NewNeutralizeEffect = new NeutralizeNextSpellEffect(Params);

            Params.GlobalPlayerContext.ActivePlayer.Enchant = EnchantHelper.CreatePassiveEnchant(Name, new List<BaseEffect>() { NewNeutralizeEffect }, IconHolder.Icons.sprPlayerAntiMagic);
            return "Magic Resistance";
        }

        protected override BaseEffect DoCopy()
        {
            return new EnchantMagicResistanceEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
