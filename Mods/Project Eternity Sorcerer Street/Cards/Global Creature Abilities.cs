using System;
using System.IO;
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
        public bool ChainPairedElements;//Fire and Earth lands chain together, Water and Air lands too.
        public bool ProtectEnchantedCreatures;//Creatures with an enchantment cannot be targeted by spells.
        public bool ProtectPlayersFromSpells;
        public bool ProtectLowerRankedLands;//Players cannot invade the lands of the players ranked below them.

        public GlobalCreatureAbilities()
        {
        }

        public GlobalCreatureAbilities(BinaryReader BR)
        {
            SpellDamageReduction = BR.ReadInt32();
            DefenderAttacksFirst = BR.ReadBoolean();
            PreventDuplicateSummoning = BR.ReadBoolean();
            DisableEndBattleAbilities = BR.ReadBoolean();
            ProtectPlayersFromSingleFlash = BR.ReadBoolean();
            DisableMoveAndExchange = BR.ReadBoolean();
            IgnoreSummoningRequirements = BR.ReadBoolean();
            DisableTerritoryAbilities = BR.ReadBoolean();
            TurnDrawCount = BR.ReadInt32();
            IncreaseRareCardCosts = BR.ReadBoolean();
            RestrictNormalDieToFourThroughSix = BR.ReadBoolean();
            ProtectTerritoryLevel = BR.ReadBoolean();
            ProtectTerritoryElement = BR.ReadBoolean();
            BattleRegeneration = BR.ReadBoolean();
            ChainPairedElements = BR.ReadBoolean();
            ProtectEnchantedCreatures = BR.ReadBoolean();
            ProtectPlayersFromSpells = BR.ReadBoolean();
            ProtectLowerRankedLands = BR.ReadBoolean();
        }

        public void Save(BinaryWriter BW)
        {
            BW.Write(SpellDamageReduction);
            BW.Write(DefenderAttacksFirst);
            BW.Write(PreventDuplicateSummoning);
            BW.Write(DisableEndBattleAbilities);
            BW.Write(ProtectPlayersFromSingleFlash);
            BW.Write(DisableMoveAndExchange);
            BW.Write(IgnoreSummoningRequirements);
            BW.Write(DisableTerritoryAbilities);
            BW.Write(TurnDrawCount);
            BW.Write(IncreaseRareCardCosts);
            BW.Write(RestrictNormalDieToFourThroughSix);
            BW.Write(ProtectTerritoryLevel);
            BW.Write(ProtectTerritoryElement);
            BW.Write(BattleRegeneration);
            BW.Write(ChainPairedElements);
            BW.Write(ProtectEnchantedCreatures);
            BW.Write(ProtectPlayersFromSpells);
            BW.Write(ProtectLowerRankedLands);
        }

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
            ChainPairedElements |= Abilities.ChainPairedElements;
            ProtectEnchantedCreatures |= Abilities.ProtectEnchantedCreatures;
            ProtectPlayersFromSpells |= Abilities.ProtectPlayersFromSpells;
            ProtectLowerRankedLands |= Abilities.ProtectLowerRankedLands;
        }

        public bool HasAnyAbility()
        {
            if (SpellDamageReduction > 0 || TurnDrawCount > 1 || DefenderAttacksFirst || PreventDuplicateSummoning || DisableEndBattleAbilities || ProtectPlayersFromSingleFlash)
            {
                return true;
            }

            if (ChainPairedElements || ProtectEnchantedCreatures || ProtectPlayersFromSpells || ProtectLowerRankedLands)
            {
                return true;
            }

            return DisableMoveAndExchange || IgnoreSummoningRequirements || DisableTerritoryAbilities || IncreaseRareCardCosts || RestrictNormalDieToFourThroughSix || ProtectTerritoryLevel
                || ProtectTerritoryElement || BattleRegeneration;
        }

        public static GlobalCreatureAbilities GetAllActiveGlobalAbilities(List<TerrainSorcererStreet> ListSummonedCreature, WorldEnchant ActiveWorldEnchant, WeatherAbility ActiveWeatherAbility)
        {
            GlobalCreatureAbilities AllGlobalAbilities = new GlobalCreatureAbilities();
            if (ActiveWorldEnchant != null)
            {
                AllGlobalAbilities.Add(ActiveWorldEnchant.Abilities);
            }
            if (ActiveWeatherAbility != null)
            {
                AllGlobalAbilities.Add(ActiveWeatherAbility.GlobalAbilities);
            }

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
