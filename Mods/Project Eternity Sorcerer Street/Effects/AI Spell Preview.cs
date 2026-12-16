using System.Collections.Generic;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class AISpellPreview
    {
        public readonly SpellActivationContext SpellContext;
        public List<SpellActivationContext> ListTargetSpellContext;
        public AISpellTargetScoring TargetScoring;
        public AIExpectedCreatureState ExpectedCreatureState;
        public AISpellResourcesEstimates ResourceEstimates;
        // Set by an effect the AI must not use on this target; the target is then left out of the spell's score.
        public bool TargetExcludedByAI;
        // Shared by the forecast scoring the spell, so each player's routes are only searched once.
        public Dictionary<Player, AIMovementForecast> DicAIMovementForecastByPlayer;
        public AIExpectedPlayerState ExpectedPlayerState;
        public int SpellDamageReduction;

        public AISpellPreview(SpellActivationContext SpellContext)
        {
            this.SpellContext = SpellContext;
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
                // An effect may preview another spell, which aims everything at its own target.
                Params.AISpellPreview = this;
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

    }
}
