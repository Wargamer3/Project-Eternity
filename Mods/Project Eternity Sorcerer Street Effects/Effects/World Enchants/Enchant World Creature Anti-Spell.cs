using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// Creatures with an enchantment cannot be targeted by spells.
    /// </summary>
    public sealed class EnchantWorldCreatureAntiSpellEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Enchant World Creature Anti-Spell";
        private const string EnchantName = "Anti-Spell";
        private const int AILandValueDivider = 10;

        public EnchantWorldCreatureAntiSpellEffect()
            : this(null)
        {
        }

        public EnchantWorldCreatureAntiSpellEffect(SorcererStreetBattleParams Params)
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
                if (Territory.DefendingCreature.Enchant != null)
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
            WorldAbilities.ProtectEnchantedCreatures = true;
            EnchantHelper.EnchantWorld(Params.Map, LocalContext.SpellContext, EnchantName, WorldAbilities, null);
            return EnchantName;
        }

        protected override BaseEffect DoCopy()
        {
            return new EnchantWorldCreatureAntiSpellEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
