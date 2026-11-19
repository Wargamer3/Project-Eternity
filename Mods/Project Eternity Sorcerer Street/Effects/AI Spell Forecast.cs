using System;
using System.Collections.Generic;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Skill;
using static ProjectEternity.Core.Units.UnitMapComponent;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>Scores a spell in hand for the AI, using AIMovementForecast when the spell changes a roll or a landing.</summary>
    internal sealed class AISpellForecast
    {
        private readonly SorcererStreetMap Map;
        private readonly Player SpellUser;
        private readonly int GoldReserve;
        private readonly Dictionary<Player, AIMovementForecast> DicAIMovementForecast;

        public AISpellForecast(SorcererStreetMap Map, Player SpellUser, int GoldReserve)
        {
            DicAIMovementForecast = new Dictionary<Player, AIMovementForecast>();
            this.Map = Map;
            this.SpellUser = SpellUser;
            this.GoldReserve = GoldReserve;
        }

        public long GetSpellValue(Card HandCard, out SpellActivationContext SpellContext)
        {
            SpellContext = null;
            SpellCard HandSpell;
            if (!SpellUser.CanUseCard(HandCard, Map, null, out HandSpell, out _))
            {
                return 0;
            }

            int SpellCost = SpellUser.GetFinalCardCost(HandSpell, Map);
            if (SpellUser.Gold - SpellCost < GoldReserve)
            {
                return 0;
            }

            SorcererStreetBattleParams Params = Map.SorcererStreetParams;
            SorcererStreetBattleContext PreviousContext = new SorcererStreetBattleContext(Params.GlobalContext);
            Player PreviousPlayer = Params.GlobalPlayerContext.ActivePlayer;
            int PreviousPlayerIndex = Params.GlobalPlayerContext.ActivePlayerIndex;
            SpellActivationContext PreviousSpell = Params.GlobalSpellContext;
            AISpellPreview PreviousPreview = Params.AISpellPreview;
            Params.GlobalSpellContext = new SpellActivationContext(SpellUser, HandSpell);
            Params.AISpellPreview = new AISpellPreview(Params.GlobalSpellContext);
            try
            {
                return GetTargetSpellScore(HandSpell, SpellCost, out SpellContext);
            }
            finally
            {
                Params.GlobalContext.RestoreActivation(PreviousContext);
                Params.GlobalPlayerContext.SetPlayer(PreviousPlayerIndex, PreviousPlayer);
                Params.GlobalSpellContext = PreviousSpell;
                Params.AISpellPreview = PreviousPreview;
            }
        }

        private long GetTargetSpellScore(SpellCard HandSpell, int SpellCost, out SpellActivationContext BestSpellContext)
        {
            BestSpellContext = null;
            if (HandSpell.ListSpell.Count != 1 || (HandSpell.SpellType != SpellCard.SpellTypes.SingleFlash && HandSpell.SpellType != SpellCard.SpellTypes.MultiFlash
                && HandSpell.SpellType != SpellCard.SpellTypes.SingleEnchant && HandSpell.SpellType != SpellCard.SpellTypes.MultiEnchant))
            {
                return 0;
            }

            ManualSkill Spell = HandSpell.ListSpell[0];
            SorcererStreetBattleParams Params = Map.SorcererStreetParams;
            if (!Spell.Target.PreviewForAI(Spell))
            {
                return 0;
            }

            return GetTargetSpellScore(Spell, Params.GlobalSpellContext, SpellCost, GetExpectedDiscardCost(HandSpell), out BestSpellContext);
        }

        internal TerrainSorcererStreet GetTerritoryAbilityTarget(TerrainSorcererStreet Source, out long BestAbilityValue)
        {
            BestAbilityValue = 0;
            if (!Map.CanUseTerritoryAbility(SpellUser, Source, out int AbilityCost))
            {
                return null;
            }

            if (SpellUser.Gold - AbilityCost < GoldReserve)
            {
                return null;
            }

            ManualSkill TerritorySpell = Source.DefendingCreature.TerritoryAbility;
            if (TerritorySpell == null)
            {
                return null;
            }

            ManualSkill Spell = new ManualSkill(TerritorySpell);
            TerritoryAbilityCast PreviousAbility = Map.PendingTerritoryAbility;
            SorcererStreetBattleParams Params = Map.SorcererStreetParams;
            SorcererStreetBattleContext PreviousContext = new SorcererStreetBattleContext(Params.GlobalContext);
            Player PreviousPlayer = Params.GlobalPlayerContext.ActivePlayer;
            int PreviousPlayerIndex = Params.GlobalPlayerContext.ActivePlayerIndex;
            SpellActivationContext PreviousSpell = Params.GlobalSpellContext;
            AISpellPreview PreviousPreview = Params.AISpellPreview;
            TerritoryAbilityCast Preview = new TerritoryAbilityCast(SpellUser, Source, Spell);
            Map.PendingTerritoryAbility = Preview;
            SpellActivationContext SpellContext = new SpellActivationContext(Preview);
            Params.GlobalSpellContext = SpellContext;
            Params.AISpellPreview = new AISpellPreview(SpellContext);
            try
            {
                if (!Spell.Target.PreviewForAI(Spell) || Params.AISpellPreview.ScoreAllTargets)
                {
                    return null;
                }
                BestAbilityValue = GetTargetSpellScore(Spell, SpellContext, AbilityCost, 0, out SpellActivationContext BestSpellContext);
                if (BestSpellContext != null && BestAbilityValue > 0)
                {
                    return BestSpellContext.Terrain;
                }
                return null;
            }
            finally
            {
                Params.GlobalContext.RestoreActivation(PreviousContext);
                Params.GlobalPlayerContext.SetPlayer(PreviousPlayerIndex, PreviousPlayer);
                Params.GlobalSpellContext = PreviousSpell;
                Params.AISpellPreview = PreviousPreview;
                Map.PendingTerritoryAbility = PreviousAbility;
            }
        }

        private long GetTargetSpellScore(ManualSkill Spell, SpellActivationContext SpellContext, int SpellCost, long EstimatedDiscardCost, out SpellActivationContext BestSpellContext)
        {
            BestSpellContext = null;
            SorcererStreetBattleParams Params = Map.SorcererStreetParams;
            AISpellPreview TargetPreview = Params.AISpellPreview;
            List<SpellActivationContext> ListTargetSpellContext = TargetPreview.ListSpellTargets;
            if (ListTargetSpellContext.Count == 0 || !CollectForecastEffects(Spell, out List<BaseEffect> ListSpellEffect) || ListSpellEffect.Count == 0)
            {
                return 0;
            }

            ManualSkill TargetSkill = Spell;
            int SpellDamageReduction = Map.GetGlobalCreatureAbilities().SpellDamageReduction;
            bool EnchantSpell = SpellContext.SpellType == SpellCard.SpellTypes.SingleEnchant || SpellContext.SpellType == SpellCard.SpellTypes.MultiEnchant;
            decimal BestTargetGoldValue = 0;
            decimal TotalTargetGoldValue = 0;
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
                    Player.PlayerAbilities TargetAbilities = TargetPlayer.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant);
                    if (!TargetSkill.CanActivateEffectsOnTarget(TargetPlayer.Effects) || (TargetPlayer.Enchant != null && !EnchantHelper.RemovesEnchantments(TargetSkill)
                        && TargetAbilities.NeutralizeNextSpell))
                    {
                        continue;
                    }
                }

                AISpellPreview Preview = new AISpellPreview(TargetSpellContext)
                {
                    ResourceEstimates = new AISpellResourcesEstimates(Params, TargetSpellContext, SpellCost),
                    SpellDamageReduction = SpellDamageReduction,
                };
                if (TargetCreature != null)
                {
                    Preview.ExpectedCreatureState = new AIExpectedCreatureState(Territory);
                }
                if (Territory == null && EnchantSpell)
                {
                    Preview.BaseDiceAbilities = TargetSpellContext.Target.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.None);
                }

                AIExpectedCreatureState ExpectedCreatureState = Preview.ExpectedCreatureState;
                if (!Preview.PreviewEffects(Params, ListSpellEffect))
                {
                    BestSpellContext = null;
                    return 0;
                }

                decimal TargetGoldValue = Preview.ResourceEstimates.EstimatedGoldValue;
                if (Preview.ListTransportLanding != null && Preview.ListTransportLanding.Count > 0)
                {
                    Player TargetPlayer = TargetSpellContext.Target;
                    if (TargetPlayer != SpellUser && TargetPlayer.TeamIndex == SpellUser.TeamIndex)
                    {
                        continue;
                    }
                    TargetGoldValue += GetTransportLandingGoldValue(Preview);
                }
                if (ExpectedCreatureState != null)
                {
                    if (ExpectedCreatureState.EnchantmentName != null)
                    {
                        ExpectedCreatureState.EnchantmentGoldEstimate -= GetCurrentCreatureEnchantValue(TargetSpellContext, Territory);
                    }
                    TargetGoldValue += ExpectedCreatureState.GetValue(Map, SpellUser);
                }
                if (Preview.DiceAbilities != null)
                {
                    Player TargetPlayer = TargetSpellContext.Target;
                    bool TargetsOpponent = TargetPlayer.TeamIndex != SpellUser.TeamIndex;
                    if (!TargetPreview.ScoreAllTargets && ((TargetPlayer != SpellUser && !TargetsOpponent) || !CanReplaceDiceEnchant(TargetSpellContext, Preview.BaseDiceAbilities)))
                    {
                        continue;
                    }
                    TargetGoldValue += GetDiceLandingGoldValue(TargetPlayer, Preview.DiceAbilities);
                }
                else if (Territory == null && EnchantSpell)
                {
                    TargetGoldValue -= SpellBoardValue.GetPlayerEnchantValue(Map, TargetSpellContext);
                }

                TotalTargetGoldValue += TargetGoldValue;
                if (TargetGoldValue > BestTargetGoldValue)
                {
                    BestTargetGoldValue = TargetGoldValue;
                    BestSpellContext = TargetSpellContext;
                }
            }

            if (TargetPreview.ScoreAllTargets)
            {
                BestTargetGoldValue = TotalTargetGoldValue;
                BestSpellContext = SpellContext;
            }
            else if (TargetPreview.SelectsRandomPlayer)
            {
                BestTargetGoldValue = TotalTargetGoldValue / ListTargetSpellContext.Count;
                BestSpellContext = SpellContext;
            }
            return decimal.ToInt64(decimal.Truncate(BestTargetGoldValue)) - SpellCost - EstimatedDiscardCost;
        }

        private long GetCurrentCreatureEnchantValue(SpellActivationContext SpellContext, TerrainSorcererStreet Territory)
        {
            Enchant Enchant = Territory.DefendingCreature.Enchant;
            if (Enchant == null || Enchant.Skill == null || !Map.SorcererStreetParams.DicEffect.TryGetValue(Enchant.Skill.Name, out BaseEffect Effect))
            {
                return 0;
            }

            AIExpectedCreatureState CurrentCreatureState = new AIExpectedCreatureState(Territory);
            SorcererStreetBattleParams Params = Map.SorcererStreetParams;
            AISpellPreview Preview = new AISpellPreview(SpellContext)
            {
                ExpectedCreatureState = CurrentCreatureState,
                ResourceEstimates = new AISpellResourcesEstimates(Params, SpellContext),
                SpellDamageReduction = Map.GetGlobalCreatureAbilities().SpellDamageReduction,
            };
            if (Preview.PreviewEffects(Params, new List<BaseEffect> { Effect }))
            {
                return CurrentCreatureState.EnchantmentGoldEstimate + SpellBoardValue.GetTargetGoldEstimateForSpellUser(SpellContext, Preview.ResourceEstimates.EstimatedGoldValue);
            }
            return 0;
        }

        private decimal GetTransportLandingGoldValue(AISpellPreview Preview)
        {
            Player TargetPlayer = Preview.SpellContext.Target;
            AIMovementForecast SpellUserForecast = GetMovementForecast(SpellUser);
            Player.PlayerAbilities SpellUserAbilities = SpellUser.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant);
            decimal SpellUserRollValue = SpellUserForecast.GetExpectedRollValue(SpellUserAbilities);
            int SpellUserGoldAfterCast = Preview.ResourceEstimates.SpellUserGold;
            if (TargetPlayer == SpellUser)
            {
                return SpellUserForecast.GetExpectedTransportValue(Preview.ListTransportLanding, SpellUserGoldAfterCast) - SpellUserRollValue;
            }

            AIMovementForecast TargetForecast = GetMovementForecast(TargetPlayer);
            Player.PlayerAbilities TargetAbilities = TargetPlayer.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant);
            decimal RelocatedRollValue = 0;
            foreach (TerrainSorcererStreet Destination in Preview.ListTransportLanding)
            {
                RelocatedRollValue += TargetForecast.GetExpectedRollValue(TargetAbilities, Destination.WorldPosition, DirectionNone);
            }

            TerrainSorcererStreet SpellUserTerrain = Map.GetTerrain(SpellUser.GamePiece.Position);
            return SpellUserForecast.GetImmediateLandingValue(SpellUserTerrain,
                SpellUserGoldAfterCast) - SpellUserRollValue + TargetForecast.GetExpectedRollValue(TargetAbilities) - RelocatedRollValue / Preview.ListTransportLanding.Count;
        }

        private void SetSpellTargetForAI(SpellActivationContext SpellContext, CreatureCard TargetCreature)
        {
            SorcererStreetBattleParams Params = Map.SorcererStreetParams;
            int TargetPlayerIndex = Map.ListPlayer.IndexOf(SpellContext.Target);
            Params.GlobalContext.SetMapEffectTarget(Map, TargetCreature, TargetPlayerIndex, SpellContext.Terrain, TargetCreature, TargetPlayerIndex);
            Params.GlobalContext.Selection = SpellContext;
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

                for (int E = 0; E < Activation.ListEffect.Count; E++)
                {
                    List<AutomaticSkillTargetType> ListTarget = Activation.ListEffectTargetReal[E];
                    if (ListTarget.Count != 1 || ListTarget[0].TargetType != SorcererStreetAutomaticTargetType.SelfTargetType || !CollectForecastEffect(Activation.ListEffect[E], ListSpellEffect))
                    {
                        return false;
                    }
                }
            }
            return true;
        }

        private decimal GetDiceLandingGoldValue(Player TargetPlayer, Player.PlayerAbilities DiceAbilities)
        {
            AIMovementForecast Forecast = GetMovementForecast(TargetPlayer);
            Player.PlayerAbilities CurrentAbilities = TargetPlayer.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant);
            decimal LandingGoldValue = Forecast.GetExpectedRollValue(DiceAbilities) - Forecast.GetExpectedRollValue(CurrentAbilities);
            if (TargetPlayer.TeamIndex != SpellUser.TeamIndex)
            {
                return -LandingGoldValue;
            }
            return LandingGoldValue;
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

        private bool CanReplaceDiceEnchant(SpellActivationContext TargetSpellContext, Player.PlayerAbilities BaseAbilities)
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
            AISpellPreview Preview = new AISpellPreview(TargetSpellContext)
            {
                BaseDiceAbilities = BaseAbilities,
                ResourceEstimates = new AISpellResourcesEstimates(Params, TargetSpellContext),
            };
            return Preview.PreviewEffects(Params, new List<BaseEffect> { Activation.ListEffect[0] }) && Preview.DiceAbilities != null;
        }

        private long GetExpectedDiscardCost(SpellCard HandSpell)
        {
            if (HandSpell.DiscardCost == 0)
            {
                return 0;
            }

            long TotalDiscardValue = 0;
            foreach (Card HandCard in SpellUser.ListCardInHand)
            {
                if (HandCard != HandSpell)
                {
                    TotalDiscardValue += HandCard.MagicCost;
                }
            }
            return TotalDiscardValue * HandSpell.DiscardCost / (SpellUser.ListCardInHand.Count - 1);
        }

    }
}
