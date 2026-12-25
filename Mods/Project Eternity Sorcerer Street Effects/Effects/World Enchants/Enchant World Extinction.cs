using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// A creature with other copies in play is destroyed when a battle starts.
    /// </summary>
    public sealed class EnchantWorldExtinctionEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Enchant World Extinction";
        private const string EnchantName = "Extinction";
        private const int MinimumCopies = 2;
        private const int AILandValueDivider = 5;

        public EnchantWorldExtinctionEffect()
            : this(null)
        {
        }

        public EnchantWorldExtinctionEffect(SorcererStreetBattleParams Params)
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
                if (CopiesInPlayRequirement.CountCopies(Params.Map.ListSummonedCreature, Territory.DefendingCreature) >= MinimumCopies)
                {
                    TeamValues.AddValueAI(Territory.PlayerOwner, -Territory.CurrentValue / AILandValueDivider);
                }
            }

            long EnchantValue = SpellBoardValue.GetWorldEnchantValueForAI(Params.Map, SpellContext, TeamValues.GetLeadAI(SpellContext.SpellUser));
            Params.AIEffectPreview.ResourceEstimates.AddBoardGoldEstimate(EnchantValue);
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            GlobalCreatureAbilities WorldAbilities = new GlobalCreatureAbilities();
            DestroyCreatureEffect ExtinctionDeath = new DestroyCreatureEffect(Params);
            ExtinctionDeath.Target = DestroyCreatureEffect.Targets.Self;
            Enchant BattleEnchant = EnchantHelper.CreateEnchant(EnchantName, new SorcererStreetBattleStartRequirement(Params), ExtinctionDeath);
            CopiesInPlayRequirement CopyRequirement = new CopiesInPlayRequirement(Params);
            CopyRequirement.MinimumCopies = MinimumCopies;
            BattleEnchant.Skill.CurrentSkillLevel.ListActivation[0].ListRequirement.Add(CopyRequirement);
            BattleEnchant.Skill.Description = "Extinction: other copies in play";
            EnchantHelper.EnchantWorld(Params.Map, LocalContext.SpellContext, EnchantName, WorldAbilities, BattleEnchant);
            return EnchantName;
        }

        protected override BaseEffect DoCopy()
        {
            return new EnchantWorldExtinctionEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
