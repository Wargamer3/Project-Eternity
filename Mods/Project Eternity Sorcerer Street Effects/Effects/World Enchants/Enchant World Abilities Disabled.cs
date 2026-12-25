using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// Territory abilities and the abilities that activate at the end of a battle have no effect.
    /// </summary>
    public sealed class EnchantWorldAbilitiesDisabledEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Enchant World Abilities Disabled";
        private const string EnchantName = "Abilities Disabled";
        private const int AIAbilityValue = 50;

        public EnchantWorldAbilitiesDisabledEffect()
            : this(null)
        {
        }

        public EnchantWorldAbilitiesDisabledEffect(SorcererStreetBattleParams Params)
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
                if (Territory.DefendingCreature.TerritoryAbility != null)
                {
                    TeamValues.AddValueAI(Territory.PlayerOwner, -AIAbilityValue);
                }
            }

            long EnchantValue = SpellBoardValue.GetWorldEnchantValueForAI(Params.Map, SpellContext, TeamValues.GetLeadAI(SpellContext.SpellUser));
            Params.AIEffectPreview.ResourceEstimates.AddBoardGoldEstimate(EnchantValue);
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            GlobalCreatureAbilities WorldAbilities = new GlobalCreatureAbilities();
            WorldAbilities.DisableTerritoryAbilities = true;
            WorldAbilities.DisableEndBattleAbilities = true;
            EnchantHelper.EnchantWorld(Params.Map, LocalContext.SpellContext, EnchantName, WorldAbilities, null);
            return EnchantName;
        }

        protected override BaseEffect DoCopy()
        {
            return new EnchantWorldAbilitiesDisabledEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
