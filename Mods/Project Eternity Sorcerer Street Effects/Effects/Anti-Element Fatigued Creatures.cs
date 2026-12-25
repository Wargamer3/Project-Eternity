using System.IO;
using System.Collections.Generic;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// Every fatigued creature of the board loses its land effect.
    /// </summary>
    public sealed class AntiElementFatiguedCreaturesEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Anti-Element Fatigued Creatures";

        public AntiElementFatiguedCreaturesEffect()
            : this(null)
        {
        }

        public AntiElementFatiguedCreaturesEffect(SorcererStreetBattleParams Params)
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
            return GetFatiguedTerritories().Count > 0;
        }

        public override bool PreviewForAI()
        {
            SpellActivationContext SpellContext = Params.AIEffectPreview.SpellContext;
            if (SpellContext == null)
            {
                return false;
            }

            long EstimatedValue = 0;
            foreach (TerrainSorcererStreet FatiguedTerritory in GetFatiguedTerritories())
            {
                AIExpectedCreatureState FatiguedCreature = new AIExpectedCreatureState(FatiguedTerritory);
                string Element = Params.Map.TerrainHolder.ListTerrainType[FatiguedTerritory.TerrainTypeIndex];
                int LandHP = BattleTerrainBonuses.GetLandBonus(FatiguedCreature.Creature.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.None), Element, FatiguedTerritory.LandLevel);
                long LostDefenseValue = FatiguedCreature.EstimateBattleStatChangeInGold(Params.Map, LandHP, 0);
                if (FatiguedCreature.Owner.TeamIndex == SpellContext.SpellUser.TeamIndex)
                {
                    LostDefenseValue = -LostDefenseValue;
                }

                EstimatedValue += LostDefenseValue;
            }

            Params.AIEffectPreview.ResourceEstimates.AddBoardGoldEstimate(EstimatedValue);
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            foreach (TerrainSorcererStreet FatiguedTerritory in GetFatiguedTerritories())
            {
                Enchant LandLimit = EnchantHelper.CreatePassiveEnchant(EnchantAntiElementEffect.Name, new LandBonusLimitEffect(Params), IconHolder.Icons.sprCreatureAntiElement);
                EnchantHelper.EnchantCreature(Params.Map, FatiguedTerritory, LandLimit);
            }

            return "Anti-Element";
        }

        private List<TerrainSorcererStreet> GetFatiguedTerritories()
        {
            List<TerrainSorcererStreet> ListFatiguedTerritory = new List<TerrainSorcererStreet>();
            foreach (TerrainSorcererStreet CreatureTerritory in Params.Map.ListSummonedCreature)
            {
                if (CreatureTerritory.DefendingCreature.IsFatigued)
                {
                    ListFatiguedTerritory.Add(CreatureTerritory);
                }
            }

            return ListFatiguedTerritory;
        }

        protected override BaseEffect DoCopy()
        {
            return new AntiElementFatiguedCreaturesEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
