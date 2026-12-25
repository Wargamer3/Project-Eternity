using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// Fire and Earth lands chain together, Water and Air lands too.
    /// </summary>
    public sealed class EnchantWorldCrossElementChainsEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Enchant World Cross-Element Chains";
        private const string EnchantName = "Cross-Element Chains";
        private const int AIValueDivider = 2;

        public EnchantWorldCrossElementChainsEffect()
            : this(null)
        {
        }

        public EnchantWorldCrossElementChainsEffect(SorcererStreetBattleParams Params)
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
            foreach (TerrainSorcererStreet Territory in Params.Map.ListSummonedCreature)
            {
                int ChainLevel = Params.Map.GetTerrainChainLevel(Territory, false);
                int PairedChainLevel = Params.Map.GetTerrainChainLevel(Territory, true);
                TeamValues.AddValueAI(Territory.PlayerOwner, (Territory.CalculateValue(PairedChainLevel) - Territory.CalculateValue(ChainLevel)) / AIValueDivider);
            }

            long EnchantValue = SpellBoardValue.GetWorldEnchantValueForAI(Params.Map, SpellContext, TeamValues.GetLeadAI(SpellContext.SpellUser));
            Params.AIEffectPreview.ResourceEstimates.AddBoardGoldEstimate(EnchantValue);
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            GlobalCreatureAbilities WorldAbilities = new GlobalCreatureAbilities();
            WorldAbilities.ChainPairedElements = true;
            EnchantHelper.EnchantWorld(Params.Map, LocalContext.SpellContext, EnchantName, WorldAbilities, null);
            return EnchantName;
        }

        protected override BaseEffect DoCopy()
        {
            return new EnchantWorldCrossElementChainsEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
