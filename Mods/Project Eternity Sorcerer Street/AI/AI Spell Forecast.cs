using System;
using System.Collections.Generic;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Skill;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class AISpellForecast
    {
        private const byte EmotionalSpellsOnEnemies = 1;
        private const byte CalmSpellsOnEnemies = 3;
        private static readonly int[] ArraySurvivingTargetPercent = new int[] { 100, 80, 70, 60, 50, 40, 30, 20, 0 };
        private static readonly int[] ArrayAllyTargetPercent = new int[] { 0, 20, 30, 40, 50, 60, 70, 80, 100 };

        private readonly SorcererStreetMap Map;
        private readonly Player SpellUser;
        private readonly PlayerCharacterAIParameters Preferences;
        private readonly int GoldReserve;
        private readonly Dictionary<Player, AIMovementForecast> DicAIMovementForecast;

        public AISpellForecast(SorcererStreetMap Map, Player SpellUser, int GoldReserve)
        {
            DicAIMovementForecast = new Dictionary<Player, AIMovementForecast>();
            this.Map = Map;
            this.SpellUser = SpellUser;
            this.GoldReserve = GoldReserve;
            Preferences = SpellUser.Inventory.Character.Character.PlayerCharacterAIParameter;
        }

        public long GetSpellValueForAI(Card HandCard, out SpellActivationContext SpellContext)
        {
            SpellContext = null;
            SpellCard HandSpell;
            if (!SpellUser.CanUseCard(HandCard, Map, null, out HandSpell, out _) || SpellUser.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant).LosesNextSpell)
            {
                return 0;
            }

            int SpellCost = SpellUser.GetFinalCardCost(HandSpell, Map);
            if (SpellUser.Gold - SpellCost < GoldReserve)
            {
                return 0;
            }

            return GetHandSpellValueForAI(HandSpell, new SpellActivationContext(SpellUser, HandSpell), SpellCost, out SpellContext);
        }

        /// <summary>
        /// Value of the best way to cast the spell. With a Synthesis, the context tells which card to discard.
        /// </summary>
        public long GetHandSpellValueForAI(SpellCard HandSpell, SpellActivationContext HandSpellContext, int SpellCost, out SpellActivationContext BestSpellContext)
        {
            BestSpellContext = null;
            if (HandSpell.ListSpell.Count == 0 || (HandSpell.SpellType != SpellCard.SpellTypes.SingleFlash && HandSpell.SpellType != SpellCard.SpellTypes.MultiFlash
                && HandSpell.SpellType != SpellCard.SpellTypes.SingleEnchant && HandSpell.SpellType != SpellCard.SpellTypes.MultiEnchant))
            {
                return 0;
            }

            if (!HandSpell.HasSynthesis())
            {
                return GetSkillValueForAI(HandSpell.ListSpell[0], HandSpellContext, SpellCost, GetExpectedDiscardCost(HandSpell), out BestSpellContext);
            }

            long BestSpellValue = 0;
            foreach (Card DiscardedCard in GetSynthesisDiscardsAI(HandSpell, HandSpellContext))
            {
                SpellActivationContext DiscardContext = new SpellActivationContext(HandSpellContext);
                DiscardContext.ListDiscardedCard = new List<Card>() { DiscardedCard };
                ManualSkill Spell = HandSpell.GetSpellForDiscard(Map, DiscardContext);
                long SpellValue = GetSkillValueForAI(Spell, DiscardContext, SpellCost, DiscardedCard.MagicCost, out SpellActivationContext TargetSpellContext);
                if (TargetSpellContext != null && (BestSpellContext == null || SpellValue > BestSpellValue))
                {
                    BestSpellContext = TargetSpellContext;
                    BestSpellValue = SpellValue;
                }
            }

            return BestSpellValue;
        }

        /// <summary>
        /// The cheapest card that triggers the Synthesis and the cheapest one that does not.
        /// </summary>
        private List<Card> GetSynthesisDiscardsAI(SpellCard HandSpell, SpellActivationContext HandSpellContext)
        {
            Card CheapestSynthesisCard = null;
            Card CheapestOtherCard = null;
            foreach (Card HandCard in SpellUser.ListCardInHand)
            {
                if (HandCard == HandSpell)
                {
                    continue;
                }

                if (HandSpell.IsSynthesizedBy(Map, HandSpellContext, HandCard))
                {
                    if (CheapestSynthesisCard == null || HandCard.MagicCost < CheapestSynthesisCard.MagicCost)
                    {
                        CheapestSynthesisCard = HandCard;
                    }
                }
                else if (CheapestOtherCard == null || HandCard.MagicCost < CheapestOtherCard.MagicCost)
                {
                    CheapestOtherCard = HandCard;
                }
            }

            List<Card> ListDiscardedCard = new List<Card>();
            if (CheapestSynthesisCard != null)
            {
                ListDiscardedCard.Add(CheapestSynthesisCard);
            }

            if (CheapestOtherCard != null)
            {
                ListDiscardedCard.Add(CheapestOtherCard);
            }

            return ListDiscardedCard;
        }

        public long GetSkillValueForAI(ManualSkill Skill, SpellActivationContext SpellContext, out SpellActivationContext BestSpellContext)
        {
            return GetSkillValueForAI(Skill, SpellContext, 0, 0, out BestSpellContext);
        }

        private long GetSkillValueForAI(ManualSkill Skill, SpellActivationContext SpellContext, int SpellCost, long EstimatedDiscardCost, out SpellActivationContext BestSpellContext)
        {
            BestSpellContext = null;
            SorcererStreetBattleParams Params = Map.SorcererStreetParams;
            AIEffectPreview OuterPreview = Params.AIEffectPreview;
            SpellActivationContext OuterSpellContext = Params.GlobalSpellContext;
            Params.GlobalSpellContext = SpellContext;
            Params.AIEffectPreview = new AIEffectPreview(SpellContext);
            long SkillGoldEstimate = 0;
            if (Skill.Target.PreviewForAI(Skill))
            {
                SkillGoldEstimate = GetTargetSpellScore(Skill, SpellContext, SpellCost, EstimatedDiscardCost, out BestSpellContext);
            }

            Params.AIEffectPreview = OuterPreview;
            Params.GlobalSpellContext = OuterSpellContext;
            return SkillGoldEstimate;
        }

        public SpellActivationContext GetTerritoryAbilitySpellContextForAI(TerrainSorcererStreet SourceTerritory, out long BestAbilityValue)
        {
            BestAbilityValue = 0;
            if (!ActionPanelUseTerritoryAbility.CanUseTerritoryAbility(Map, SpellUser, SourceTerritory))
            {
                return null;
            }

            int AbilityCost = ActionPanelUseTerritoryAbility.GetTerritoryAbilityCost(SourceTerritory);
            if (SpellUser.Gold - AbilityCost < GoldReserve)
            {
                return null;
            }

            ManualSkill CreatureAbility = SourceTerritory.DefendingCreature.TerritoryAbility;
            if (CreatureAbility == null)
            {
                return null;
            }

            ManualSkill Spell = new ManualSkill(CreatureAbility);
            SorcererStreetBattleParams Params = Map.SorcererStreetParams;
            TerritoryAbilitySource PreviewAbility = new TerritoryAbilitySource(SpellUser, SourceTerritory, Spell);
            SpellActivationContext SpellContext = new SpellActivationContext(PreviewAbility);
            Params.GlobalSpellContext = SpellContext;
            Params.AIEffectPreview = new AIEffectPreview(SpellContext);
            SpellActivationContext AISelectedSpellContext = null;
            if (Spell.Target.PreviewForAI(Spell))
            {
                BestAbilityValue = GetTargetSpellScore(Spell, SpellContext, AbilityCost, 0, out SpellActivationContext BestSpellContext);
                if (BestSpellContext != null && BestAbilityValue > 0)
                {
                    AISelectedSpellContext = BestSpellContext;
                }
            }
            Params.AIEffectPreview = null;

            return AISelectedSpellContext;
        }

        private long GetTargetSpellScore(ManualSkill Spell, SpellActivationContext SpellContext, int SpellCost, long EstimatedDiscardCost, out SpellActivationContext BestSpellContext)
        {
            BestSpellContext = null;
            SorcererStreetBattleParams Params = Map.SorcererStreetParams;
            AIEffectPreview TargetPreview = Params.AIEffectPreview;
            List<SpellActivationContext> ListTargetSpellContext = TargetPreview.ListTargetSpellContext;
            if (ListTargetSpellContext.Count == 0 || !CollectForecastEffects(Spell, out List<BaseEffect> ListSpellEffect) || ListSpellEffect.Count == 0)
            {
                return 0;
            }

            ManualSkill TargetSkill = Spell;
            int SpellDamageReduction = Map.GetGlobalCreatureAbilities().SpellDamageReduction;
            bool EnchantSpell = SpellContext.SpellType == SpellCard.SpellTypes.SingleEnchant || SpellContext.SpellType == SpellCard.SpellTypes.MultiEnchant;
            AISpellTargetScoring TargetScoring = TargetPreview.TargetScoring;
            AISpellWideEstimates SpellWideEstimates = new AISpellWideEstimates();
            List<AIScoredSpellTarget> ListScoredTarget = new List<AIScoredSpellTarget>();
            bool HasPositivePreferredEnemy = false;
            foreach (SpellActivationContext TargetSpellContext in ListTargetSpellContext)
            {
                TerrainSorcererStreet Territory = TargetSpellContext.Terrain;
                CreatureCard TargetCreature = null;
                if (Territory != null)
                {
                    TargetCreature = Territory.DefendingCreature;
                }

                SetSpellTargetForAI(TargetSpellContext, TargetCreature);
                if (TargetCreature != null)
                {
                    if (!TargetSkill.CanActivateEffectsOnTarget(TargetCreature.Effects))
                    {
                        continue;
                    }
                }
                else if (Territory == null)
                {
                    Player TargetPlayer = TargetSpellContext.Target;
                    if (!TargetSkill.CanActivateEffectsOnTarget(TargetPlayer.Effects) || EnchantHelper.NeutralizesSpell(TargetPlayer, TargetSkill))
                    {
                        continue;
                    }
                }

                AIEffectPreview Preview = new AIEffectPreview(TargetSpellContext)
                {
                    ResourceEstimates = new AISpellResourcesEstimates(Params, TargetSpellContext, SpellCost),
                    SpellDamageReduction = SpellDamageReduction,
                    DicAIMovementForecastByPlayer = DicAIMovementForecast,
                    SpellWideEstimates = SpellWideEstimates,
                };
                if (TargetCreature != null)
                {
                    Preview.ExpectedCreatureState = new AIExpectedCreatureState(Territory);
                }
                if (Territory == null)
                {
                    Preview.ExpectedPlayerState = new AIExpectedPlayerState(TargetSpellContext.Target);
                }

                AIExpectedCreatureState ExpectedCreatureState = Preview.ExpectedCreatureState;
                if (!Preview.PreviewEffects(Params, ListSpellEffect))
                {
                    BestSpellContext = null;
                    return 0;
                }

                if (Preview.TargetExcludedByAI)
                {
                    continue;
                }

                decimal TargetGoldValue = Preview.ResourceEstimates.EstimatedGoldValue;
                if (ExpectedCreatureState != null)
                {
                    if (ExpectedCreatureState.EnchantmentName != null)
                    {
                        ExpectedCreatureState.EnchantmentGoldEstimate -= ExpectedCreatureState.GetCurrentEnchantmentGoldEstimate(Map, TargetSpellContext);
                    }
                    TargetGoldValue += ExpectedCreatureState.GetValue(Map, SpellUser);
                }
                AIExpectedPlayerState ExpectedPlayerState = Preview.ExpectedPlayerState;
                if (ExpectedPlayerState != null && ExpectedPlayerState.HasChangedAbilities)
                {
                    Player TargetPlayer = TargetSpellContext.Target;
                    bool TargetsOpponent = TargetPlayer.TeamIndex != SpellUser.TeamIndex;
                    if (!TargetScoring.AffectsAllTargets && ((TargetPlayer != SpellUser && !TargetsOpponent) || !CanReplaceEnchantForAI(TargetSpellContext)))
                    {
                        continue;
                    }
                    TargetGoldValue += ExpectedPlayerState.GetRollGoldValue(GetMovementForecast(TargetPlayer), SpellUser);
                }
                else if (Territory == null && EnchantSpell)
                {
                    TargetGoldValue -= SpellBoardValue.GetPlayerEnchantValue(Map, TargetSpellContext);
                }

                Player TargetOwner = TargetSpellContext.Target;
                if (Territory != null)
                {
                    TargetOwner = Territory.PlayerOwner;
                }

                if (!IsTargetKeptAI(TargetOwner, ExpectedCreatureState))
                {
                    continue;
                }

                bool IsPreferredEnemy = IsPreferredEnemyAI(TargetOwner);
                if (IsPreferredEnemy && TargetGoldValue > 0)
                {
                    HasPositivePreferredEnemy = true;
                }

                ListScoredTarget.Add(new AIScoredSpellTarget(TargetSpellContext, TargetGoldValue, IsPreferredEnemy));
            }

            bool KeepsPreferredEnemiesOnly = HasPositivePreferredEnemy && !TargetScoring.AffectsAllTargets;
            foreach (AIScoredSpellTarget ScoredTarget in ListScoredTarget)
            {
                if (!KeepsPreferredEnemiesOnly || ScoredTarget.IsPreferredEnemy)
                {
                    TargetScoring.AddTargetGoldValue(ScoredTarget.TargetSpellContext, ScoredTarget.TargetGoldValue);
                }
            }

            if (TargetScoring.AffectsAllTargets && !SpellWideEstimates.HasEnoughTargetPoints())
            {
                BestSpellContext = null;
                return 0;
            }

            decimal SpellGoldValue = TargetScoring.GetSpellGoldValue(SpellContext, out BestSpellContext);

            return decimal.ToInt64(decimal.Truncate(SpellGoldValue)) - SpellCost - EstimatedDiscardCost - SpellWideEstimates.GetSourceLossGoldEstimate();
        }

        private bool IsTargetKeptAI(Player TargetOwner, AIExpectedCreatureState ExpectedCreatureState)
        {
            if (TargetOwner == null)
            {
                return true;
            }

            if (TargetOwner != SpellUser && TargetOwner.TeamIndex == SpellUser.TeamIndex)
            {
                return RandomHelper.Next(100) < ArrayAllyTargetPercent[GetPreferenceIndex(Preferences.PlayerAlliances)];
            }

            if (TargetOwner.TeamIndex != SpellUser.TeamIndex && ExpectedCreatureState != null && ExpectedCreatureState.HP > 0 && ExpectedCreatureState.HP < ExpectedCreatureState.Creature.CurrentHP)
            {
                return RandomHelper.Next(100) < ArraySurvivingTargetPercent[GetPreferenceIndex(Preferences.SpellDamage)];
            }

            return true;
        }

        private bool IsPreferredEnemyAI(Player TargetOwner)
        {
            if (TargetOwner == null || TargetOwner.TeamIndex == SpellUser.TeamIndex)
            {
                return false;
            }

            switch (Preferences.SpellsOnCepters)
            {
                case EmotionalSpellsOnEnemies:
                    return TargetOwner == SpellUser.LastHostileSpellUser;

                case CalmSpellsOnEnemies:
                    return IsLeadingTeamAI(TargetOwner.TeamIndex);

                default:
                    return false;
            }
        }

        private bool IsLeadingTeamAI(int TeamIndex)
        {
            int HighestTotalMagic = int.MinValue;
            foreach (Team CompetingTeam in Map.DicTeam.Values)
            {
                HighestTotalMagic = Math.Max(HighestTotalMagic, CompetingTeam.TotalMagic);
            }

            return Map.DicTeam[TeamIndex].TotalMagic >= HighestTotalMagic;
        }

        private static int GetPreferenceIndex(byte Preference)
        {
            return Math.Clamp(Convert.ToInt32(Preference), 1, 9) - 1;
        }

        private void SetSpellTargetForAI(SpellActivationContext SpellContext, CreatureCard TargetCreature)
        {
            SorcererStreetBattleParams Params = Map.SorcererStreetParams;
            int TargetPlayerIndex = Map.ListPlayer.IndexOf(SpellContext.Target);
            Params.GlobalContext.SetMapEffectTarget(Map, TargetCreature, TargetPlayerIndex, SpellContext.Terrain, TargetCreature, TargetPlayerIndex);
            Params.GlobalContext.SpellContext = SpellContext;
            Params.GlobalSpellContext = SpellContext;
            Params.GlobalPlayerContext.SetPlayer(TargetPlayerIndex, SpellContext.Target);
        }

        private static bool CollectForecastEffects(ManualSkill Spell, out List<BaseEffect> ListSpellEffect)
        {
            ListSpellEffect = new List<BaseEffect>();
            for (int E = Spell.ListEffect.Count - 1; E >= 0; E--)
            {
                if (!CollectForecastEffect(Spell.ListEffect[E], ListSpellEffect))
                {
                    return false;
                }
            }
            return true;
        }

        private static bool CollectForecastEffect(BaseEffect Effect, List<BaseEffect> ListSpellEffect)
        {
            ListSpellEffect.Add(Effect);

            foreach (BaseAutomaticSkill FollowingSkill in Effect.ListFollowingSkill)
            {
                BaseSkillLevel Level = FollowingSkill.CurrentSkillLevel;
                if (Level.ActivationsCount == 0 || Level.ListActivation.Count == 0)
                {
                    continue;
                }
                if (Level.ListActivation.Count != 1)
                {
                    return false;
                }

                BaseSkillActivation Activation = Level.ListActivation[0];
                if (Activation.ActivationPercentage != 100)
                {
                    return false;
                }
                foreach (BaseSkillRequirement Requirement in Activation.ListRequirement)
                {
                    if (Requirement.SkillRequirementName != BaseSkillRequirement.OnCreatedRequirementName)
                    {
                        return false;
                    }
                }

                if (Activation.Target.TargetType != SorcererStreetAutomaticTargetType.SelfTargetType)
                {
                    return false;
                }

                foreach (BaseEffect FollowingEffect in Activation.ListEffect)
                {
                    if (!CollectForecastEffect(FollowingEffect, ListSpellEffect))
                    {
                        return false;
                    }
                }
            }
            return true;
        }

        private AIMovementForecast GetMovementForecast(Player TargetPlayer)
        {
            if (!DicAIMovementForecast.TryGetValue(TargetPlayer, out AIMovementForecast Forecast))
            {
                Forecast = new AIMovementForecast(Map, Map.ListPlayer.IndexOf(TargetPlayer));
                DicAIMovementForecast.Add(TargetPlayer, Forecast);
            }
            return Forecast;
        }

        private bool CanReplaceEnchantForAI(SpellActivationContext TargetSpellContext)
        {
            Player TargetPlayer = TargetSpellContext.Target;
            if (TargetPlayer.Enchant == null)
            {
                return true;
            }

            BaseAutomaticSkill EnchantSkill = TargetPlayer.Enchant.Skill;
            if (EnchantSkill == null || EnchantSkill.CurrentSkillLevel.ListActivation.Count != 1)
            {
                return false;
            }

            BaseSkillActivation Activation = EnchantSkill.CurrentSkillLevel.ListActivation[0];
            if (Activation.ListEffect.Count != 1 || Activation.ListEffect[0].ListFollowingSkill.Count != 0)
            {
                return false;
            }

            SorcererStreetBattleParams Params = Map.SorcererStreetParams;
            AIEffectPreview Preview = new AIEffectPreview(TargetSpellContext)
            {
                ExpectedPlayerState = new AIExpectedPlayerState(TargetPlayer),
                ResourceEstimates = new AISpellResourcesEstimates(Params, TargetSpellContext),
            };
            return Preview.PreviewEffects(Params, new List<BaseEffect> { Activation.ListEffect[0] }) && Preview.ExpectedPlayerState.HasChangedAbilities;
        }

        private long GetExpectedDiscardCost(SpellCard HandSpell)
        {
            if (HandSpell.DiscardCost == 0)
            {
                return 0;
            }

            long TotalDiscardValue = 0;
            int DiscardChoiceCount = 0;
            foreach (Card HandCard in SpellUser.ListCardInHand)
            {
                if (HandCard != HandSpell)
                {
                    TotalDiscardValue += HandCard.MagicCost;
                    DiscardChoiceCount++;
                }
            }

            return TotalDiscardValue * HandSpell.DiscardCost / Math.Max(1, DiscardChoiceCount);
        }

    }
}
