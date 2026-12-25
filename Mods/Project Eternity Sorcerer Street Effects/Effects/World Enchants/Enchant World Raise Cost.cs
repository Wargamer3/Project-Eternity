using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// Cards of rarity S cost half as much again. Cards of rarity R and E cost twice as much.
    /// </summary>
    public sealed class EnchantWorldRaiseCostEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Enchant World Raise Cost";
        private const string EnchantName = "Raise Cost";

        public EnchantWorldRaiseCostEffect()
            : this(null)
        {
        }

        public EnchantWorldRaiseCostEffect(SorcererStreetBattleParams Params)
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
            SpellActivationContext SpellContext = Params.AIEffectPreview.SpellContext;
            if (SpellContext == null)
            {
                return false;
            }

            AITeamValues TeamValues = new AITeamValues(Params.Map);
            foreach (Team MatchTeam in Params.Map.DicTeam.Values)
            {
                foreach (Player TeamMember in MatchTeam.ListPlayer)
                {
                    foreach (Card HandCard in TeamMember.ListCardInHand)
                    {
                        if (SpellBoardValue.IsUnknownToAI(HandCard, TeamMember, SpellContext.SpellUser))
                        {
                            continue;
                        }

                        if (HandCard.Rarity == Card.CardRarities.Strange)
                        {
                            TeamValues.AddValueAI(TeamMember, -HandCard.MagicCost / 2);
                        }
                        else if (HandCard.Rarity == Card.CardRarities.Rare || HandCard.Rarity == Card.CardRarities.Extra)
                        {
                            TeamValues.AddValueAI(TeamMember, -HandCard.MagicCost);
                        }
                    }
                }
            }

            long EnchantValue = SpellBoardValue.GetWorldEnchantValueForAI(Params.Map, SpellContext, TeamValues.GetLeadAI(SpellContext.SpellUser));
            Params.AIEffectPreview.ResourceEstimates.AddBoardGoldEstimate(EnchantValue);
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            GlobalCreatureAbilities WorldAbilities = new GlobalCreatureAbilities();
            WorldAbilities.IncreaseRareCardCosts = true;
            EnchantHelper.EnchantWorld(Params.Map, LocalContext.SpellContext, EnchantName, WorldAbilities, null);
            return EnchantName;
        }

        protected override BaseEffect DoCopy()
        {
            return new EnchantWorldRaiseCostEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
