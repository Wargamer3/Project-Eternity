using System;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class EnchantRemoveEnchantEffect : SorcererStreetEffect
    {
        public static string Name = EnchantHelper.RemoveEnchantEffectName;

        public EnchantRemoveEnchantEffect()
            : base(Name, false)
        {
        }

        public EnchantRemoveEnchantEffect(SorcererStreetBattleParams Params)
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

        public override bool PreviewForAI()
        {
            AISpellPreview Preview = Params.AISpellPreview;
            if (Preview.ExpectedCreatureState != null)
            {
                Preview.ExpectedCreatureState.SetEnchantmentGoldEstimate(string.Empty, 0);
                return true;
            }

            if (Preview.SpellContext.Terrain != null)
            {
                return false;
            }

            long EnchantmentGoldValue = SpellBoardValue.GetPlayerEnchantValue(Params.Map, Preview.SpellContext);
            Preview.ResourceEstimates.AddBoardGoldEstimate(-EnchantmentGoldValue);
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            if (LocalContext.SelfCreature.Creature != null)
            {
                LocalContext.SelfCreature.Creature.Enchant = null;
                LocalContext.SelfCreature.Creature.ClearAbilities();
            }
            else
            {
                LocalContext.SelfCreature.Owner.Enchant = null;
                LocalContext.SelfCreature.Owner.ClearAbilities();
            }

            return "Remove Enchant";
        }

        protected override BaseEffect DoCopy()
        {
            EnchantRemoveEnchantEffect NewEffect = new EnchantRemoveEnchantEffect(Params);

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
