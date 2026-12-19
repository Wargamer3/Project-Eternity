using System;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{//User gains (target creature's MHP x5G) magic if target creature is destroyed by a spell or territory ability
    public sealed class EnchantSoulHuntEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Enchant Soul Hunt";

        public EnchantSoulHuntEffect()
            : base(Name, false)
        {
        }

        public EnchantSoulHuntEffect(SorcererStreetBattleParams Params)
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
            AIExpectedCreatureState ExpectedCreatureState = Params.AIEffectPreview.ExpectedCreatureState;
            if (ExpectedCreatureState == null)
            {
                return false;
            }

            long HighestAffordableEnemySpellValue = SpellBoardValue.GetHighestAffordableEnemySpellCardValue(Params.Map, ExpectedCreatureState.Owner);
            ExpectedCreatureState.SpellUserGoldEstimate += Math.Min(ExpectedCreatureState.MaxHP * 5L, HighestAffordableEnemySpellValue);
            ExpectedCreatureState.SetEnchantmentGoldEstimate(Name, 0);
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            GainGoldEffect NewGainGoldEffect = new GainGoldEffect(Params);
            NewGainGoldEffect.Value = "selfcreature.mhp*5";
            NewGainGoldEffect.Target = GainGoldEffect.Targets.SourcePlayer;

            LocalContext.SelfCreature.Creature.Enchant = EnchantHelper.CreateEnchant(Name, new SorcererStreetDestroyedOutsideBattleRequirement(), NewGainGoldEffect, IconHolder.Icons.sprPlayerFairyLight);

            Player SpellUser;
            if (LocalContext.SpellContext != null)
            {
                SpellUser = LocalContext.SpellContext.SpellUser;
            }
            else
            {
                SpellUser = Params.Map.ListPlayer[Params.Map.ActivePlayerIndex];
            }
            LocalContext.SelfCreature.Creature.Enchant.SourcePlayer = SpellUser;
            return "Soul Hunt";
        }

        protected override BaseEffect DoCopy()
        {
            EnchantSoulHuntEffect NewEffect = new EnchantSoulHuntEffect(Params);

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
