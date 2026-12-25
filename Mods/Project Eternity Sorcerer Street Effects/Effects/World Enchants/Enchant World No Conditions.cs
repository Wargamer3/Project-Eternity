using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// Placing a creature only requires its magic cost.
    /// </summary>
    public sealed class EnchantWorldNoConditionsEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Enchant World No Conditions";
        private const string EnchantName = "No Conditions";

        public EnchantWorldNoConditionsEffect()
            : this(null)
        {
        }

        public EnchantWorldNoConditionsEffect(SorcererStreetBattleParams Params)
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
                    for (int C = 0; C < TeamMember.ListCardInHand.Count; C++)
                    {
                        CreatureCard HandCreature = TeamMember.GetCreatureInHand(C);
                        if (HandCreature != null && (HandCreature.DiscardCardRequired > 0 || HandCreature.DicTerrainRequiement.Count > 0))
                        {
                            TeamValues.AddValueAI(TeamMember, SpellBoardValue.GetCardValueForAI(HandCreature));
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
            WorldAbilities.IgnoreSummoningRequirements = true;
            EnchantHelper.EnchantWorld(Params.Map, LocalContext.SpellContext, EnchantName, WorldAbilities, null);
            return EnchantName;
        }

        protected override BaseEffect DoCopy()
        {
            return new EnchantWorldNoConditionsEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
