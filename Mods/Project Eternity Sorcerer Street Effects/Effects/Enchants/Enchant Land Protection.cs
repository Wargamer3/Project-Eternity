using System;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{//Target territory cannot be targeted by spells or territory abilities (except those that dispel Single Enchant effects).
    public sealed class EnchantLandProtectionEffect : SorcererStreetCreatureEffect
    {
        public static string Name = "Sorcerer Street Enchant Land Protection";

        public EnchantLandProtectionEffect()
            : base(Name, false)
        {
        }

        public EnchantLandProtectionEffect(SorcererStreetBattleParams Params)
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

        protected override bool PreviewCreatureForAI()
        {
            AIExpectedCreatureState ExpectedCreatureState = Params.AISpellPreview.ExpectedCreatureState;
            ExpectedCreatureState.SetEnchantmentGoldEstimate(Name, SpellBoardValue.GetHighestAffordableEnemySpellCardValue(Params.Map, ExpectedCreatureState.Territory.PlayerOwner) * 2);
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            LocalContext.SelfCreature.Creature.Enchant = EnchantHelper.CreatePassiveEnchant(Name, new TargetProtectionEffect(Params), IconHolder.Icons.sprCreatureLandProtection);
            return "Land Protection";
        }

        protected override BaseEffect DoCopy()
        {
            EnchantLandProtectionEffect NewEffect = new EnchantLandProtectionEffect(Params);

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
