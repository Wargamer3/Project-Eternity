using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>Runs battle entry, transformations, each creature's modifiers, and board support in their gameplay order.</summary>
    public sealed class BattlePreparationSequence
    {

        private readonly SorcererStreetBattleContext Battle;

        public Steps NextStep;
        public enum Steps
        {
            InvaderProtection,
            DefenderProtection,
            InvaderEntry,
            DefenderEntry,
            InvaderCreatureTransformation,
            InvaderPlayerTransformation,
            InvaderItemTransformation,
            InvaderCreatureCombination,
            DefenderCreatureTransformation,
            DefenderPlayerTransformation,
            DefenderItemTransformation,
            DefenderCreatureCombination,
            InvaderAttackOrder,
            DefenderAttackOrder,
            CaptureAttackOrder,
            InvaderCreatureModifiers,
            InvaderPlayerEnchantModifiers,
            InvaderEnchantModifiers,
            InvaderItemModifiers,
            DefenderLandBonus,
            DefenderCreatureModifiers,
            DefenderPlayerEnchantModifiers,
            DefenderEnchantModifiers,
            DefenderItemModifiers,
            InvaderBoosts,
            DefenderBoosts,
            Complete
        }

        public bool IsComplete
        {
            get
            {
                return NextStep == Steps.Complete && !Battle.AbilitySequence.HasPendingAbility;
            }
        }

        public BattlePreparationSequence(SorcererStreetBattleContext Battle)
        {
            this.Battle = Battle;
        }

        public void StartPreparation(bool Simulation)
        {
            Battle.CommitBattleItems(Simulation);
            NextStep = Steps.InvaderProtection;
        }

        public void AdvancePreparation()
        {
            if (Battle.AbilitySequence.HasPendingAbility)
            {
                return;
            }
            if (Battle.InvaderCreature.DisplacedFromBattle || Battle.DefenderCreature.DisplacedFromBattle)
            {
                NextStep = Steps.Complete;
                return;
            }

            // Native checks the HP without land after each numeric modifier group, not after every preparation event.
            if (Battle.InvaderCreature.Creature.CurrentHP + Battle.InvaderCreature.BonusHP == 0 || Battle.DefenderCreature.Creature.CurrentHP + Battle.DefenderCreature.BonusHP == 0)
            {
                switch (NextStep)
                {
                    case Steps.InvaderPlayerEnchantModifiers:
                    case Steps.InvaderEnchantModifiers:
                    case Steps.InvaderItemModifiers:
                        NextStep = Steps.DefenderLandBonus;
                        break;

                    case Steps.DefenderPlayerEnchantModifiers:
                    case Steps.DefenderEnchantModifiers:
                    case Steps.DefenderItemModifiers:
                    case Steps.InvaderBoosts:
                        NextStep = Steps.Complete;
                        break;
                }
            }

            switch (NextStep)
            {
                case Steps.InvaderProtection:
                    StartStep(Battle.InvaderCreature, Battle.DefenderCreature, BattleAttackRules.BeforeBattleStartRequirement, Steps.DefenderProtection);
                    break;

                case Steps.DefenderProtection:
                    StartStep(Battle.DefenderCreature, Battle.InvaderCreature, BattleAttackRules.BeforeBattleStartRequirement, Steps.InvaderEntry);
                    break;

                case Steps.InvaderEntry:
                    StartStep(Battle.InvaderCreature, Battle.DefenderCreature, BattleAttackRules.BattleStartRequirement, Steps.DefenderEntry);
                    break;

                case Steps.DefenderEntry:
                    StartStep(Battle.DefenderCreature, Battle.InvaderCreature, BattleAttackRules.BattleStartRequirement, Steps.InvaderCreatureTransformation);
                    break;

                case Steps.InvaderCreatureTransformation:
                    StartStep(Battle.InvaderCreature, Battle.DefenderCreature, BattleAttackRules.CreatureTransformationRequirement, Steps.InvaderPlayerTransformation);
                    break;

                case Steps.InvaderPlayerTransformation:
                    StartStep(Battle.InvaderCreature, Battle.DefenderCreature, BattleAttackRules.PlayerTransformationRequirement, Steps.InvaderItemTransformation);
                    break;

                case Steps.InvaderItemTransformation:
                    StartStep(Battle.InvaderCreature, Battle.DefenderCreature, BattleAttackRules.ItemTransformationRequirement, Steps.InvaderCreatureCombination);
                    break;

                case Steps.InvaderCreatureCombination:
                    StartStep(Battle.InvaderCreature, Battle.DefenderCreature, BattleAttackRules.CreatureCombinationRequirement, Steps.DefenderCreatureTransformation);
                    break;

                case Steps.DefenderCreatureTransformation:
                    StartStep(Battle.DefenderCreature, Battle.InvaderCreature, BattleAttackRules.CreatureTransformationRequirement, Steps.DefenderPlayerTransformation);
                    break;

                case Steps.DefenderPlayerTransformation:
                    StartStep(Battle.DefenderCreature, Battle.InvaderCreature, BattleAttackRules.PlayerTransformationRequirement, Steps.DefenderItemTransformation);
                    break;

                case Steps.DefenderItemTransformation:
                    StartStep(Battle.DefenderCreature, Battle.InvaderCreature, BattleAttackRules.ItemTransformationRequirement, Steps.DefenderCreatureCombination);
                    break;

                case Steps.DefenderCreatureCombination:
                    StartStep(Battle.DefenderCreature, Battle.InvaderCreature, BattleAttackRules.CreatureCombinationRequirement, Steps.InvaderAttackOrder);
                    break;

                case Steps.InvaderAttackOrder:
                    StartStep(Battle.InvaderCreature, Battle.DefenderCreature, BattleAttackRules.AttackOrderRequirement, Steps.DefenderAttackOrder);
                    break;

                case Steps.DefenderAttackOrder:
                    StartStep(Battle.DefenderCreature, Battle.InvaderCreature, BattleAttackRules.AttackOrderRequirement, Steps.CaptureAttackOrder);
                    break;

                case Steps.CaptureAttackOrder:
                    Battle.SetCreatures(Battle.InvaderCreature, Battle.DefenderCreature);
                    BattleAttackRules.DetermineAttackOrder(Battle, out BattleCreatureInfo FirstAttacker, out BattleCreatureInfo SecondAttacker);
                    Battle.RecordBattleAttackOrder(FirstAttacker);
                    NextStep = Steps.InvaderCreatureModifiers;
                    break;

                case Steps.InvaderCreatureModifiers:
                    StartStep(Battle.InvaderCreature, Battle.DefenderCreature, BattleAttackRules.CreatureModifierRequirement, Steps.InvaderPlayerEnchantModifiers);
                    break;

                case Steps.InvaderPlayerEnchantModifiers:
                    StartStep(Battle.InvaderCreature, Battle.DefenderCreature, BattleAttackRules.PlayerEnchantModifierRequirement, Steps.InvaderEnchantModifiers);
                    break;

                case Steps.InvaderEnchantModifiers:
                    StartStep(Battle.InvaderCreature, Battle.DefenderCreature, BattleAttackRules.CreatureBattleModifierRequirement, Steps.InvaderItemModifiers);
                    break;

                case Steps.InvaderItemModifiers:
                    StartStep(Battle.InvaderCreature, Battle.DefenderCreature, BattleAttackRules.ItemModifierRequirement, Steps.DefenderLandBonus);
                    break;

                case Steps.DefenderLandBonus:
                    ApplyAdditionalLandBonus();
                    NextStep = Steps.DefenderCreatureModifiers;
                    break;

                case Steps.DefenderCreatureModifiers:
                    StartStep(Battle.DefenderCreature, Battle.InvaderCreature, BattleAttackRules.CreatureModifierRequirement, Steps.DefenderPlayerEnchantModifiers);
                    break;

                case Steps.DefenderPlayerEnchantModifiers:
                    StartStep(Battle.DefenderCreature, Battle.InvaderCreature, BattleAttackRules.PlayerEnchantModifierRequirement, Steps.DefenderEnchantModifiers);
                    break;

                case Steps.DefenderEnchantModifiers:
                    StartStep(Battle.DefenderCreature, Battle.InvaderCreature, BattleAttackRules.CreatureBattleModifierRequirement, Steps.DefenderItemModifiers);
                    break;

                case Steps.DefenderItemModifiers:
                    StartStep(Battle.DefenderCreature, Battle.InvaderCreature, BattleAttackRules.ItemModifierRequirement, Steps.InvaderBoosts);
                    break;

                case Steps.InvaderBoosts:
                    StartStep(Battle.InvaderCreature, Battle.DefenderCreature, BattleAttackRules.BoostRequirement, Steps.DefenderBoosts);
                    break;

                case Steps.DefenderBoosts:
                    StartStep(Battle.DefenderCreature, Battle.InvaderCreature, BattleAttackRules.BoostRequirement, Steps.Complete);
                    break;
            }
        }

        private void StartStep(BattleCreatureInfo SelfCreature, BattleCreatureInfo OpponentCreature, string Requirement, Steps FollowingStep)
        {
            Battle.SetCreatures(SelfCreature, OpponentCreature);
            Battle.AbilityPlayback.StartAbilities(Requirement);
            NextStep = FollowingStep;
        }

        public static void InitializeTerrainBonuses(SorcererStreetBattleContext Battle)
        {
            TerrainSorcererStreet Territory = Battle.ActiveTerrain;
            CardAbilities DefenderAbilities = Battle.DefenderCreature.Creature.GetCurrentAbilities(Battle.EffectActivationPhase);
            string TerrainType = Battle.TerrainHolder.ListTerrainType[Territory.TerrainTypeIndex];
            Battle.DefenderCreature.LandHP = 0;
            // Universal land affinity is applied later, after the invader's modifiers.
            if (!DefenderAbilities.LandEffectLimit && HasMatchingElement(DefenderAbilities, TerrainType))
            {
                Battle.DefenderCreature.LandHP = Territory.LandLevel * 10;
            }
            Battle.InvaderCreature.BonusST = GetSupportBonus(Battle, Battle.InvaderCreature.Owner.TeamIndex);
            Battle.DefenderCreature.BonusST = GetSupportBonus(Battle, Battle.DefenderCreature.Owner.TeamIndex);
        }

        private void ApplyAdditionalLandBonus()
        {
            BattleCreatureInfo Defender = Battle.DefenderCreature;
            CardAbilities Abilities = Defender.Creature.GetCurrentAbilities(Battle.EffectActivationPhase);
            if (Defender.LandHP == 0 && Abilities.LandEffectNoLimit && !Abilities.LandEffectLimit && !Defender.Creature.IsParalyzed(Battle.EffectActivationPhase))
            {
                Defender.LandHP = Battle.ActiveTerrain.LandLevel * 10;
            }
        }

        public static int GetLandBonus(CardAbilities Abilities, string TerrainType, int LandLevel)
        {
            if (!Abilities.LandEffectLimit && (Abilities.LandEffectNoLimit || HasMatchingElement(Abilities, TerrainType)))
            {
                return LandLevel * 10;
            }
            return 0;
        }

        public static bool HasMatchingElement(CardAbilities Abilities, string TerrainType)
        {
            switch (TerrainType)
            {
                case TerrainSorcererStreet.MultiElement:
                    return Abilities.ArrayElementAffinity.Length != 1 || Abilities.ArrayElementAffinity[0] != CreatureCard.ElementalAffinity.Neutral;

                case TerrainSorcererStreet.FireElement:
                    return Array.IndexOf(Abilities.ArrayElementAffinity, CreatureCard.ElementalAffinity.Fire) >= 0;

                case TerrainSorcererStreet.WaterElement:
                    return Array.IndexOf(Abilities.ArrayElementAffinity, CreatureCard.ElementalAffinity.Water) >= 0;

                case TerrainSorcererStreet.EarthElement:
                    return Array.IndexOf(Abilities.ArrayElementAffinity, CreatureCard.ElementalAffinity.Earth) >= 0;

                case TerrainSorcererStreet.AirElement:
                    return Array.IndexOf(Abilities.ArrayElementAffinity, CreatureCard.ElementalAffinity.Air) >= 0;

                default:
                    return false;
            }
        }

        private static int GetSupportBonus(SorcererStreetBattleContext Battle, int TeamIndex)
        {
            int BonusST = 0;
            foreach (TerrainSorcererStreet Territory in Battle.ListSummonedCreature)
            {
                if (Territory.PlayerOwner.TeamIndex == TeamIndex)
                {
                    Point Distance = Territory.GridPosition - Battle.ActiveTerrain.GridPosition;
                    if (Territory.LayerIndex == Battle.ActiveTerrain.LayerIndex && ((Math.Abs(Distance.X) == 1 && Distance.Y == 0) || (Math.Abs(Distance.Y) == 1 && Distance.X == 0)))
                    {
                        BonusST += 10;
                    }
                }
            }
            return BonusST;
        }

        public static List<TerrainSorcererStreet> GetBoostCreatures(List<TerrainSorcererStreet> ListSummonedCreature)
        {
            List<TerrainSorcererStreet> ListBoostCreature = new List<TerrainSorcererStreet>();
            foreach (TerrainSorcererStreet Territory in ListSummonedCreature)
            {
                bool BoostSkillFound = false;
                foreach (BaseAutomaticSkill ActiveSkill in Territory.DefendingCreature.ListActiveSkill)
                {
                    foreach (BaseSkillActivation Activation in ActiveSkill.CurrentSkillLevel.ListActivation)
                    {
                        foreach (BaseSkillRequirement Requirement in Activation.ListRequirement)
                        {
                            if (Requirement.SkillRequirementName == BattleAttackRules.BoostRequirement)
                            {
                                BoostSkillFound = true;
                                break;
                            }
                        }
                        if (BoostSkillFound)
                        {
                            break;
                        }
                    }
                    if (BoostSkillFound)
                    {
                        ListBoostCreature.Add(Territory);
                        break;
                    }
                }
            }
            return ListBoostCreature;
        }
    }
}
