using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// The level of the lands cannot be lowered and spells cannot change their element.
    /// </summary>
    public sealed class EnchantWorldLandProtectionEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Enchant World Land Protection";
        private const string EnchantName = "Land Protection";
        private const int AILandValueDivider = 10;

        public EnchantWorldLandProtectionEffect()
            : this(null)
        {
        }

        public EnchantWorldLandProtectionEffect(SorcererStreetBattleParams Params)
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
                if (Territory.LandLevel > 1)
                {
                    TeamValues.AddValueAI(Territory.PlayerOwner, Territory.CurrentValue / AILandValueDivider);
                }
            }

            long EnchantValue = SpellBoardValue.GetWorldEnchantValueForAI(Params.Map, SpellContext, TeamValues.GetLeadAI(SpellContext.SpellUser));
            Params.AIEffectPreview.ResourceEstimates.AddBoardGoldEstimate(EnchantValue);
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            GlobalCreatureAbilities WorldAbilities = new GlobalCreatureAbilities();
            WorldAbilities.ProtectTerritoryLevel = true;
            WorldAbilities.ProtectTerritoryElement = true;
            EnchantHelper.EnchantWorld(Params.Map, LocalContext.SpellContext, EnchantName, WorldAbilities, null);
            return EnchantName;
        }

        protected override BaseEffect DoCopy()
        {
            return new EnchantWorldLandProtectionEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
