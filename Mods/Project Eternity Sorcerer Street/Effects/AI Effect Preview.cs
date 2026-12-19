using System.Collections.Generic;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class AIEffectPreview
    {
        public readonly SpellActivationContext SpellContext;
        public readonly PlayerCharacterAIParameters SpellUserPreferences;
        public List<SpellActivationContext> ListTargetSpellContext;
        public AISpellTargetScoring TargetScoring;
        public AIExpectedCreatureState ExpectedCreatureState;
        public AISpellResourcesEstimates ResourceEstimates;
        public bool TargetExcludedByAI;
        public Dictionary<Player, AIMovementForecast> DicAIMovementForecastByPlayer;
        public AIExpectedPlayerState ExpectedPlayerState;
        public int SpellDamageReduction;
        public AISpellWideEstimates SpellWideEstimates;

        public AIEffectPreview(SpellActivationContext SpellContext)
        {
            this.SpellContext = SpellContext;
            SpellUserPreferences = SpellContext.SpellUser.Inventory.Character.Character.PlayerCharacterAIParameter;
            DicAIMovementForecastByPlayer = new Dictionary<Player, AIMovementForecast>();
        }

        public AIEffectPreview(AIExpectedCreatureState ExpectedCreatureState)
        {
            this.ExpectedCreatureState = ExpectedCreatureState;
            DicAIMovementForecastByPlayer = new Dictionary<Player, AIMovementForecast>();
        }

        public AIMovementForecast GetMovementForecastForAI(SorcererStreetMap Map, Player MovingPlayer)
        {
            AIMovementForecast MovementForecast;
            if (!DicAIMovementForecastByPlayer.TryGetValue(MovingPlayer, out MovementForecast))
            {
                MovementForecast = new AIMovementForecast(Map, Map.ListPlayer.IndexOf(MovingPlayer));
                DicAIMovementForecastByPlayer.Add(MovingPlayer, MovementForecast);
            }

            return MovementForecast;
        }

        public bool PreviewEffects(SorcererStreetBattleParams Params, List<BaseEffect> ListEffectToPreview)
        {
            SorcererStreetMap Map = Params.Map;
            CreatureCard TargetCreature = null;

            if (SpellContext.Terrain != null)
            {
                TargetCreature = SpellContext.Terrain.DefendingCreature;
            }

            int TargetIndex = Map.ListPlayer.IndexOf(SpellContext.Target);
            bool ForecastingCreature = ExpectedCreatureState != null;
            bool SpellEffectsPreviewed = true;

            foreach (BaseEffect EffectToPreview in ListEffectToPreview)
            {
                Params.AIEffectPreview = this;
                Params.GlobalSpellContext = SpellContext;
                Params.GlobalContext.SetMapEffectTarget(Map, TargetCreature, TargetIndex, SpellContext.Terrain, TargetCreature, TargetIndex);
                Params.GlobalContext.SpellContext = SpellContext;
                Params.GlobalPlayerContext.SetPlayer(TargetIndex, SpellContext.Target);

                if (!EffectToPreview.PreviewForAI() && (!ForecastingCreature || ExpectedCreatureState != null))
                {
                    SpellEffectsPreviewed = false;
                    break;
                }

                if (ExpectedCreatureState != null && (ExpectedCreatureState.HP == 0 || ExpectedCreatureState.ReturnsToHand))
                {
                    ExpectedCreatureState = null;
                }
            }

            return SpellEffectsPreviewed;
        }

        public void PreviewCardEffects(SorcererStreetBattleParams Params, Card PreviewedCard)
        {
            AIEffectPreview OuterPreview = Params.AIEffectPreview;
            foreach (BaseAutomaticSkill CardSkill in PreviewedCard.ListActiveSkill)
            {
                foreach (BaseSkillActivation CardActivation in CardSkill.CurrentSkillLevel.ListActivation)
                {
                    foreach (BaseEffect PreviewedEffect in CardActivation.ListEffect)
                    {
                        Params.AIEffectPreview = this;
                        PreviewedEffect.PreviewForAI();
                    }
                }
            }

            Params.AIEffectPreview = OuterPreview;
        }

    }
}
