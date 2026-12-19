using System;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class ExchangeCreaturesEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Exchange Creatures";
        private const int StrictEffectiveness = 7;

        public ExchangeCreaturesEffect()
            : base(Name, false)
        {
        }

        public ExchangeCreaturesEffect(SorcererStreetBattleParams Params)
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
            if (Params.AIEffectPreview.SpellContext == null)
            {
                return false;
            }

            SpellActivationContext SpellContext = Params.AIEffectPreview.SpellContext;
            long EstimatedGoldValue = 0;
            TerrainSorcererStreet First = SpellContext.Terrain;
            TerrainSorcererStreet Second = SpellContext.SecondaryTerrain;
            SorcererStreetMap Map = Params.Map;
            if (Params.AIEffectPreview.SpellUserPreferences.SpellEffectiveness >= StrictEffectiveness && IsElementMatchLostAI(Map, First, Second))
            {
                Params.AIEffectPreview.TargetExcludedByAI = true;
            }

            long Gain = AIExpectedCreatureState.GetDefenderChangeValue(Map, First, Second.DefendingCreature) + AIExpectedCreatureState.GetDefenderChangeValue(Map, Second, First.DefendingCreature);
            EstimatedGoldValue = Gain;
            if (SpellContext.Target.TeamIndex != SpellContext.SpellUser.TeamIndex)
            {
                EstimatedGoldValue = -Gain;
            }
            Params.AIEffectPreview.ResourceEstimates.AddBoardGoldEstimate(EstimatedGoldValue);
            return true;
        }

        private static bool IsElementMatchLostAI(SorcererStreetMap Map, TerrainSorcererStreet First, TerrainSorcererStreet Second)
        {
            CardAbilities FirstAbilities = First.DefendingCreature.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.None);
            string FirstElement = Map.TerrainHolder.ListTerrainType[First.TerrainTypeIndex];
            string SecondElement = Map.TerrainHolder.ListTerrainType[Second.TerrainTypeIndex];
            return BattleTerrainBonuses.HasMatchingElement(FirstAbilities, FirstElement) && !BattleTerrainBonuses.HasMatchingElement(FirstAbilities, SecondElement);
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            SpellActivationContext TargetSpellContext = LocalContext.SpellContext;
            TerrainSorcererStreet FirstTerritory = TargetSpellContext.Terrain;
            TerrainSorcererStreet SecondTerritory = TargetSpellContext.SecondaryTerrain;
            Player TerritoryOwner = TargetSpellContext.Target;

            CreatureCard FirstCreature = FirstTerritory.DefendingCreature;
            CreatureCard SecondCreature = SecondTerritory.DefendingCreature;
            Params.Map.RemoveSummonedCreature(FirstTerritory);
            Params.Map.RemoveSummonedCreature(SecondTerritory);
            Params.Map.PlaceSpellCreature(FirstTerritory, TerritoryOwner, SecondCreature);
            Params.Map.PlaceSpellCreature(SecondTerritory, TerritoryOwner, FirstCreature);

            return "Exchange creatures";
        }

        protected override BaseEffect DoCopy()
        {
            return new ExchangeCreaturesEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
