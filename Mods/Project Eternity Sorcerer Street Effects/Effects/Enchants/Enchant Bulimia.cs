using System;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    // Destroys a single card at random from hand of target creature's owner at Battle End
    public sealed class EnchantBulimiaEffect : SorcererStreetCreatureEffect
    {
        public static string Name = "Sorcerer Street Enchant Bulimia";

        public EnchantBulimiaEffect()
            : base(Name, false)
        {
        }

        public EnchantBulimiaEffect(SorcererStreetBattleParams Params)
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
            long CardValue = SpellBoardValue.GetExpectedDrawValue(ExpectedCreatureState.Territory.PlayerOwner.ListCardInHand);
            ExpectedCreatureState.SetEnchantmentGoldEstimate(Name, -Math.Min(CardValue, ExpectedCreatureState.EstimateBattleStatChangeInGold(Params.Map, 20, 0)));
            return true;
        }


        protected override string DoExecuteEffect()
        {
            DestroyCardsEffect Discard = new DestroyCardsEffect(Params)
            {
                CardDestroyType = DestroyCardsEffect.CardDestroyTypes.Random,
                CardLocation = DestroyCardsEffect.CardLocations.Hand,
                NumberOfCards = 1,
                BattleAnimation = "Sorcerer Street/Bulimia Discard Ability",
                Target = DestroyCardsEffect.Targets.Self
            };

            CreatureCard Target = EnchantHelper.GetCreatureEnchantTarget(LocalContext);
            Enchant Enchant = EnchantHelper.CreateEnchant(Name, new SorcererStreetAfterBattleRecoveryRequirement(Params), Discard, IconHolder.Icons.sprCreatureBulimia);
            Enchant.Skill.CurrentSkillLevel.ListActivation[0].ListRequirement.Add(new SorcererStreetIsDefendingRequirement(Params));
            Target.Enchant = Enchant;
            return "Bulimia";
        }

        protected override BaseEffect DoCopy()
        {
            EnchantBulimiaEffect NewEffect = new EnchantBulimiaEffect(Params);

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
