using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// Players cannot invade the lands of the players ranked below them.
    /// </summary>
    public sealed class EnchantWorldMercyEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Enchant World Mercy";
        private const string EnchantName = "Mercy";
        private const int AILandValueDivider = 10;

        public EnchantWorldMercyEffect()
            : this(null)
        {
        }

        public EnchantWorldMercyEffect(SorcererStreetBattleParams Params)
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
                int BetterRankedTeamCount = Params.Map.DicTeam[Territory.PlayerOwner.TeamIndex].Rank - 1;
                TeamValues.AddValueAI(Territory.PlayerOwner, BetterRankedTeamCount * Territory.CurrentValue / AILandValueDivider);
            }

            long EnchantValue = SpellBoardValue.GetWorldEnchantValueForAI(Params.Map, SpellContext, TeamValues.GetLeadAI(SpellContext.SpellUser));
            Params.AIEffectPreview.ResourceEstimates.AddBoardGoldEstimate(EnchantValue);
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            GlobalCreatureAbilities WorldAbilities = new GlobalCreatureAbilities();
            WorldAbilities.ProtectLowerRankedLands = true;
            EnchantHelper.EnchantWorld(Params.Map, LocalContext.SpellContext, EnchantName, WorldAbilities, null);
            return EnchantName;
        }

        protected override BaseEffect DoCopy()
        {
            return new EnchantWorldMercyEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
