using System;
using System.Collections.Generic;
using static ProjectEternity.GameScreens.SorcererStreetScreen.SorcererStreetBattleContext;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class GlobalCreatureAbilities
    {
        public int SpellDamageReduction;
        public bool DefenderAttacksFirst;
        public bool PreventDuplicateSummoning;
        public bool DisableEndBattleAbilities;
        public bool ProtectPlayersFromSingleFlash;
        public bool DisableMoveAndExchange;
        public bool IgnoreSummoningRequirements;
        public bool DisableTerritoryAbilities;
        public int TurnDrawCount = 1;
        public bool IncreaseRareCardCosts;
        public bool RestrictNormalDieToFourThroughSix;
        public bool ProtectTerritoryLevel;
        public bool ProtectTerritoryElement;
        public bool BattleRegeneration;

        public void Add(GlobalCreatureAbilities Abilities)
        {
            SpellDamageReduction = Math.Max(SpellDamageReduction, Abilities.SpellDamageReduction);
            DefenderAttacksFirst |= Abilities.DefenderAttacksFirst;
            PreventDuplicateSummoning |= Abilities.PreventDuplicateSummoning;
            DisableEndBattleAbilities |= Abilities.DisableEndBattleAbilities;
            ProtectPlayersFromSingleFlash |= Abilities.ProtectPlayersFromSingleFlash;
            DisableMoveAndExchange |= Abilities.DisableMoveAndExchange;
            IgnoreSummoningRequirements |= Abilities.IgnoreSummoningRequirements;
            DisableTerritoryAbilities |= Abilities.DisableTerritoryAbilities;
            TurnDrawCount = Math.Max(TurnDrawCount, Abilities.TurnDrawCount);
            IncreaseRareCardCosts |= Abilities.IncreaseRareCardCosts;
            RestrictNormalDieToFourThroughSix |= Abilities.RestrictNormalDieToFourThroughSix;
            ProtectTerritoryLevel |= Abilities.ProtectTerritoryLevel;
            ProtectTerritoryElement |= Abilities.ProtectTerritoryElement;
            BattleRegeneration |= Abilities.BattleRegeneration;
        }

        public bool HasAnyAbility()
        {
            if (SpellDamageReduction > 0 || TurnDrawCount > 1 || DefenderAttacksFirst || PreventDuplicateSummoning || DisableEndBattleAbilities || ProtectPlayersFromSingleFlash)
            {
                return true;
            }

            return DisableMoveAndExchange || IgnoreSummoningRequirements || DisableTerritoryAbilities || IncreaseRareCardCosts || RestrictNormalDieToFourThroughSix || ProtectTerritoryLevel
                || ProtectTerritoryElement || BattleRegeneration;
        }

        public static GlobalCreatureAbilities GetAllActiveGlobalAbilities(List<TerrainSorcererStreet> ListSummonedCreature)
        {
            GlobalCreatureAbilities AllGlobalAbilities = new GlobalCreatureAbilities();

            if (ListSummonedCreature == null)
            {
                return AllGlobalAbilities;
            }

            foreach (TerrainSorcererStreet ActiveTerrain in ListSummonedCreature)
            {
                if (ActiveTerrain == null || ActiveTerrain.DefendingCreature == null)
                {
                    continue;
                }

                CreatureCard ActiveCreature = ActiveTerrain.DefendingCreature;

                if (ActiveCreature.IsParalyzed(EffectActivationPhases.Enchant))
                {
                    continue;
                }

                GlobalCreatureAbilities Abilities = ActiveCreature.GlobalAbilities;
                AllGlobalAbilities.Add(Abilities);
            }

            return AllGlobalAbilities;
        }
    }
}
