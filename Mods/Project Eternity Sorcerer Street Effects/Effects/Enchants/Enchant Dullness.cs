using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    //No item can be used in a battle on the creature's land.
    public sealed class EnchantDullnessEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Enchant Dullness";

        public EnchantDullnessEffect()
            : base(Name, false)
        {
        }

        public EnchantDullnessEffect(SorcererStreetBattleParams Params)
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

            //An item is worth about 20 HP to the side that can use one.
            int DefenderHPChange = 0;
            if (SpellBoardValue.GetHandCost(ExpectedCreatureState.Owner, null, ItemCard.ItemCardType) > 0)
            {
                DefenderHPChange -= 20;
            }
            foreach (Player OpposingPlayer in Params.Map.ListPlayer)
            {
                if (OpposingPlayer.Inventory != null && OpposingPlayer.TeamIndex != ExpectedCreatureState.Owner.TeamIndex
                    && SpellBoardValue.GetHandCost(OpposingPlayer, null, ItemCard.ItemCardType) > 0)
                {
                    DefenderHPChange += 20;
                    break;
                }
            }

            ExpectedCreatureState.SetEnchantmentGoldEstimate(Name, ExpectedCreatureState.EstimateBattleStatChangeInGold(Params.Map, DefenderHPChange, 0));
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            LocalContext.SelfCreature.Creature.Enchant = EnchantHelper.CreatePassiveEnchant(Name, new BattleItemLimitEffect(Params), IconHolder.Icons.sprCreatureFistfight);
            return "Dullness";
        }

        protected override BaseEffect DoCopy()
        {
            return new EnchantDullnessEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
