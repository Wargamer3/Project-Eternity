using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// Players cannot be targeted by spells.
    /// </summary>
    public sealed class EnchantWorldPlayerAntiSpellEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Enchant World Player Anti-Spell";
        private const string EnchantName = "Anti-Spell";

        public EnchantWorldPlayerAntiSpellEffect()
            : this(null)
        {
        }

        public EnchantWorldPlayerAntiSpellEffect(SorcererStreetBattleParams Params)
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
                    TeamValues.AddValueAI(TeamMember, SpellBoardValue.GetPlayerSpellThreat(Params.Map, TeamMember));
                }
            }

            long EnchantValue = SpellBoardValue.GetWorldEnchantValueForAI(Params.Map, SpellContext, TeamValues.GetLeadAI(SpellContext.SpellUser));
            Params.AIEffectPreview.ResourceEstimates.AddBoardGoldEstimate(EnchantValue);
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            GlobalCreatureAbilities WorldAbilities = new GlobalCreatureAbilities();
            WorldAbilities.ProtectPlayersFromSpells = true;
            EnchantHelper.EnchantWorld(Params.Map, LocalContext.SpellContext, EnchantName, WorldAbilities, null);
            return EnchantName;
        }

        protected override BaseEffect DoCopy()
        {
            return new EnchantWorldPlayerAntiSpellEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
